using System;
using System.IO;
using System.Security;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace JollyTemplateAppCreator
{
    internal static class WixBootstrapperGenerator
    {
        public static string Generate(string installerDirectory, string applicationName, string manufacturer,
            string version, string wixVersion, Guid msiUpgradeCode, string msiProjectPath,
            DotNetPrerequisiteDetector.Detection runtime, bool selfContained, string? runtimeInstallerPath,
            string? vcRuntimeInstallerPath, string? webView2InstallerPath)
        {
            string bundleDirectory = Path.Combine(installerDirectory, "Bootstrapper");
            Directory.CreateDirectory(bundleDirectory);
            string bundleProject = Path.Combine(bundleDirectory, applicationName + ".Setup.wixproj");
            string relativeMsiProject = Path.GetRelativePath(bundleDirectory, msiProjectPath).Replace('/', '\\');
            string packageName = Path.GetFileNameWithoutExtension(msiProjectPath);
            string runtimeSource = "";
            string search = "";
            string prerequisite = "";
            string netfxPackage = "";
            if (!selfContained)
            {
                if (string.IsNullOrWhiteSpace(runtimeInstallerPath) || !File.Exists(runtimeInstallerPath))
                {
                    throw new FileNotFoundException("An official offline runtime installer must be selected.", runtimeInstallerPath);
                }
                if (!runtime.TargetFramework.StartsWith("net", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Unable to determine a .NET runtime major version.");
                }
                string digits = runtime.TargetFramework.Substring(3).Split('.', '-')[0];
                if (!int.TryParse(digits, out int major) || major < 5)
                {
                    throw new InvalidOperationException("Only modern .NET 5+ runtime detection is supported.");
                }
                string runtimeType = runtime.Runtime == "Microsoft.WindowsDesktop.App" ? "desktop" : "core";
                string source = Path.Combine(bundleDirectory, "Prerequisites");
                Directory.CreateDirectory(source);
                runtimeSource = Path.Combine(source, "DotNetRuntime.exe");
                File.Copy(runtimeInstallerPath, runtimeSource, true);
                netfxPackage = $"<PackageReference Include=\"WixToolset.Netfx.wixext\" Version=\"{wixVersion}\" />";
                search = $"<netfx:DotNetCoreSearch Id=\"DotNetRuntimeSearch\" RuntimeType=\"{runtimeType}\" Platform=\"x64\" MajorVersion=\"{major}\" Variable=\"DetectedDotNetRuntime\" />";
                prerequisite = "<ExePackage Id=\"DotNetRuntime\" SourceFile=\"Prerequisites\\DotNetRuntime.exe\" " +
                    "DetectCondition=\"DetectedDotNetRuntime\" InstallArguments=\"/install /quiet /norestart\" " +
                    "RepairArguments=\"/repair /quiet /norestart\" Permanent=\"yes\" Vital=\"yes\" />";
            }
            // Optional third-party prerequisites are opt-in: project inspection cannot reliably
            // establish whether native dependencies require VC++ or WebView2.
            string utilPackage = "";
            string utilNamespace = "";
            string extraSearches = "";
            string extraPackages = "";
            string prerequisiteDirectory = Path.Combine(bundleDirectory, "Prerequisites");
            if (!string.IsNullOrWhiteSpace(vcRuntimeInstallerPath) || !string.IsNullOrWhiteSpace(webView2InstallerPath))
            {
                Directory.CreateDirectory(prerequisiteDirectory);
                utilPackage = $"<PackageReference Include=\"WixToolset.Util.wixext\" Version=\"{wixVersion}\" />";
                utilNamespace = " xmlns:util=\"http://wixtoolset.org/schemas/v4/wxs/util\"";
            }
            if (!string.IsNullOrWhiteSpace(vcRuntimeInstallerPath))
            {
                File.Copy(vcRuntimeInstallerPath, Path.Combine(prerequisiteDirectory, "VC_redist.x64.exe"), true);
                extraSearches += "<util:RegistrySearch Id=\"VcRuntimeSearch\" Variable=\"VcRuntimeInstalled\" Root=\"HKLM\" " +
                    "Key=\"SOFTWARE\\Microsoft\\VisualStudio\\14.0\\VC\\Runtimes\\x64\" Value=\"Installed\" Result=\"value\" Win64=\"yes\" />";
                extraPackages += "<ExePackage Id=\"VcRuntime\" SourceFile=\"Prerequisites\\VC_redist.x64.exe\" " +
                    "DetectCondition=\"VcRuntimeInstalled = 1\" InstallArguments=\"/install /quiet /norestart\" " +
                    "RepairArguments=\"/repair /quiet /norestart\" Permanent=\"yes\" Vital=\"yes\" />";
            }
            if (!string.IsNullOrWhiteSpace(webView2InstallerPath))
            {
                File.Copy(webView2InstallerPath, Path.Combine(prerequisiteDirectory, "MicrosoftEdgeWebView2RuntimeInstallerX64.exe"), true);
                // Microsoft documents both per-machine and per-user Evergreen registrations.
                // Search the 32-bit registry view on 64-bit Windows (Win64=no).
                const string webViewKey = "SOFTWARE\\Microsoft\\EdgeUpdate\\Clients\\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
                extraSearches += $"<util:RegistrySearch Id=\"WebView2MachineSearch\" Variable=\"WebView2MachineVersion\" Root=\"HKLM\" " +
                    $"Key=\"{webViewKey}\" Value=\"pv\" Result=\"value\" Win64=\"no\" />";
                extraSearches += $"<util:RegistrySearch Id=\"WebView2UserSearch\" Variable=\"WebView2UserVersion\" Root=\"HKCU\" " +
                    $"Key=\"{webViewKey}\" Value=\"pv\" Result=\"value\" Win64=\"no\" />";
                extraPackages += "<ExePackage Id=\"WebView2Runtime\" SourceFile=\"Prerequisites\\MicrosoftEdgeWebView2RuntimeInstallerX64.exe\" " +
                    "DetectCondition=\"WebView2MachineVersion OR WebView2UserVersion\" " +
                    "InstallArguments=\"/silent /install\" Permanent=\"yes\" Vital=\"yes\" />";
            }
            string bundleGuid = CreateBundleGuid(msiUpgradeCode).ToString("D");
            string project = $$"""
                <Project Sdk="WixToolset.Sdk/{{wixVersion}}">
                  <PropertyGroup>
                    <OutputType>Bundle</OutputType>
                    <Platform>x64</Platform>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="WixToolset.Bal.wixext" Version="{{wixVersion}}" />
                    {{netfxPackage}}
                    {{utilPackage}}
                    <ProjectReference Include="{{Escape(relativeMsiProject)}}" />
                  </ItemGroup>
                </Project>
                """;
            string netfxNamespace = selfContained ? "" : " xmlns:netfx=\"http://wixtoolset.org/schemas/v4/wxs/netfx\"";
            string bundleIcon = File.Exists(Path.Combine(installerDirectory, "Assets", "App.ico"))
                ? " IconSourceFile=\"..\\Assets\\App.ico\""
                : "";
            string logoAttribute = "";
            string iconPath = Path.Combine(installerDirectory, "Assets", "App.ico");
            if (File.Exists(iconPath))
            {
                string logoPath = Path.Combine(bundleDirectory, "InstallerLogo.png");
                CreateInstallerLogo(iconPath, logoPath);
                logoAttribute = " LogoFile=\"InstallerLogo.png\"";
            }
            // Use a bundled, version-matched stock theme. Never download themes at runtime.
            string themeAttribute = "";
            string windowIconPayload = "";
            if (File.Exists(iconPath))
            {
                string overrideTheme = Path.Combine(installerDirectory, "Assets", "InstallerTheme.xml");
                string bundledDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "WixThemes", wixVersion);
                string bundledTheme = Path.Combine(bundledDirectory, "RtfTheme.xml");
                string suppliedTheme = File.Exists(overrideTheme) ? overrideTheme : bundledTheme;

                if (!File.Exists(suppliedTheme))
                {
                    throw new FileNotFoundException(
                        $"No local WiX {wixVersion} RTF theme was found. " +
                        "Install the matching theme under Assets/WixThemes/<version>/RtfTheme.xml " +
                        "in JollyTemplateAppCreator, or supply Assets/InstallerTheme.xml in the installer folder.",
                        suppliedTheme);
                }

                string generatedTheme = Path.Combine(bundleDirectory, "InstallerTheme.xml");
                XDocument theme = XDocument.Load(suppliedTheme);
                XElement? window = theme.Descendants().FirstOrDefault(element => element.Name.LocalName == "Window");
                if (window == null || !theme.Descendants().Any(element => element.Name.LocalName == "Page"))
                {
                    throw new InvalidDataException("The WiX RTF theme must contain a Window and standard Pages.");
                }

                window.SetAttributeValue("IconFile", "App.ico");
                window.Attribute("IconResource")?.Remove();

                // The stock theme expects logo.png; use the already generated application logo.
                foreach (XElement image in theme.Descendants().Where(element => element.Name.LocalName == "ImageControl"))
                {
                    if (string.Equals((string?)image.Attribute("ImageFile"), "logo.png", StringComparison.OrdinalIgnoreCase))
                    {
                        image.SetAttributeValue("ImageFile", "InstallerLogo.png");
                    }
                }

                theme.Save(generatedTheme);
                File.Copy(iconPath, Path.Combine(bundleDirectory, "App.ico"), true);
                themeAttribute = " ThemeFile=\"InstallerTheme.xml\"";
                windowIconPayload = "<Payload Name=\"App.ico\" SourceFile=\"App.ico\" Compressed=\"yes\" />" + Environment.NewLine +
                    "                      <Payload Name=\"InstallerLogo.png\" SourceFile=\"InstallerLogo.png\" Compressed=\"yes\" />";

                string overrideLocalization = Path.Combine(installerDirectory, "Assets", "InstallerTheme.wxl");
                string bundledLocalization = Path.Combine(bundledDirectory, "RtfTheme.wxl");
                string suppliedLocalization = File.Exists(overrideLocalization) ? overrideLocalization : bundledLocalization;
                if (File.Exists(suppliedLocalization))
                {
                    File.Copy(suppliedLocalization, Path.Combine(bundleDirectory, "InstallerTheme.wxl"), true);
                    themeAttribute += " LocalizationFile=\"InstallerTheme.wxl\"";
                }
            }
            string bundle = $$"""
                <Wix xmlns="http://wixtoolset.org/schemas/v4/wxs"
                     xmlns:bal="http://wixtoolset.org/schemas/v4/wxs/bal"{{netfxNamespace}}{{utilNamespace}}>
                  <Bundle Name="{{Escape(applicationName)}} Setup" Manufacturer="{{Escape(manufacturer)}}"
                          Version="{{version}}" UpgradeCode="{{bundleGuid}}"{{bundleIcon}}>
                    <BootstrapperApplication>
                      <bal:WixStandardBootstrapperApplication Theme="rtfLicense" LicenseFile="License.rtf"{{logoAttribute}}{{themeAttribute}} />
                      {{windowIconPayload}}
                    </BootstrapperApplication>
                    {{search}}
                    {{extraSearches}}
                    <Chain>
                      {{prerequisite}}
                      {{extraPackages}}
                      <MsiPackage SourceFile="$(var.{{packageName}}.TargetPath)" />
                    </Chain>
                  </Bundle>
                </Wix>
                """;
            string licensePath = Path.Combine(bundleDirectory, "License.rtf");
            string suppliedLicense = Path.Combine(installerDirectory, "Assets", "License.rtf");
            if (File.Exists(suppliedLicense))
            {
                File.Copy(suppliedLicense, licensePath, true);
            }
            else
            {
                File.WriteAllText(licensePath, CreateDefaultLicense(applicationName, manufacturer), new UTF8Encoding(false));
            }
            File.WriteAllText(bundleProject, project, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(bundleDirectory, "Bundle.wxs"), bundle, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(bundleDirectory, "README.md"),
                "# Setup.exe bootstrapper\n\nBuild the Setup.wixproj on Windows. It references the MSI project. " +
                (selfContained ? "The application is self-contained; no .NET runtime package is chained.\n" :
                $"The bundle checks for .NET {runtime.TargetFramework} ({runtime.Runtime}, x64) and chains the supplied offline installer. " +
                "Verify the selected installer is the matching official Microsoft release and architecture.\n") +
                "Optional VC++ and WebView2 prerequisites are included only when explicitly selected. " +
                "Verify offline installers, architecture, registry detection and silent switches before distribution. " +
                "The generated License.rtf is an editable generic proprietary licence template unless a licence was supplied. " +
                "Review the terms before distribution; do not apply them to open-source projects without checking their licences. " +
                "The bootstrapper logo is generated from the application icon when available. " +
                "The title-bar and taskbar icons use a bundled, version-matched WiX RTF theme. " +
                "The generator sets Window/IconFile " +
                "and embeds the application icon as a bootstrapper payload. " +
                "Test install, upgrade, repair and uninstall in a clean Windows VM.\n",
                new UTF8Encoding(false));
            return bundleProject;
        }

        private static void CreateInstallerLogo(string iconPath, string outputPath)
        {
            // Decode the application's own icon rather than substituting generic artwork.
            IconBitmapDecoder decoder = new IconBitmapDecoder(
                new Uri(Path.GetFullPath(iconPath)), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapFrame frame = decoder.Frames.OrderByDescending(item => item.PixelWidth * item.PixelHeight).First();

            const int size = 128;
            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext context = visual.RenderOpen())
            {
                double scale = Math.Min((double)size / frame.PixelWidth, (double)size / frame.PixelHeight);
                double width = frame.PixelWidth * scale;
                double height = frame.PixelHeight * scale;
                context.DrawImage(frame, new Rect((size - width) / 2, (size - height) / 2, width, height));
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using FileStream stream = File.Create(outputPath);
            encoder.Save(stream);
        }

        private static string CreateDefaultLicense(string applicationName, string manufacturer)
        {
            // A generic editable starting point, not a substitute for legal review.
            string[] paragraphs =
            {
                "END USER LICENCE AGREEMENT",
                applicationName + " - " + manufacturer,
                "Please read these terms before installing or using the software.",
                "1. Licence grant. Subject to these terms, the publisher grants you a limited, non-exclusive, non-transferable licence to install and use the software for its intended purpose.",
                "2. Ownership. The software and associated intellectual property remain the property of the publisher or its licensors. No ownership rights are transferred.",
                "3. Restrictions. You may not redistribute, sublicense, sell, or modify the software without permission, except where applicable law or a separate licence permits. Nothing here limits rights that cannot legally be excluded.",
                "4. Third-party materials. Components distributed under separate open-source or third-party licences remain subject to their respective terms, which take precedence for those components.",
                "5. Warranty. To the extent permitted by applicable law, the software is supplied without additional warranties. Your statutory consumer rights are unaffected.",
                "6. Liability. To the extent permitted by applicable law, the publisher excludes liability for indirect or consequential losses. Nothing excludes liability that cannot legally be excluded.",
                "7. Termination. This licence ends if you materially breach its terms and fail to remedy the breach where a remedy is permitted. You must then cease use and remove copies, subject to applicable law.",
                "8. Contact. For licensing enquiries, contact the software publisher using the contact details supplied with the application.",
                "This is a generic licence template. The publisher should review and customise it before distribution."
            };

            StringBuilder rtf = new StringBuilder(@"{\rtf1\ansi\deff0{\fonttbl{\f0 Segoe UI;}}\f0\fs20 ");
            foreach (string paragraph in paragraphs)
            {
                foreach (char character in paragraph)
                {
                    if (character == '\\' || character == '{' || character == '}')
                    {
                        rtf.Append('\\');
                        rtf.Append(character);
                    }
                    else if (character > 127)
                    {
                        rtf.Append("\\u");
                        rtf.Append((short)character);
                        rtf.Append('?');
                    }
                    else
                    {
                        rtf.Append(character);
                    }
                }
                rtf.Append(@"\par\par ");
            }
            rtf.Append('}');
            return rtf.ToString();
        }

        private static string Escape(string value) => SecurityElement.Escape(value) ?? string.Empty;

        private static Guid CreateBundleGuid(Guid msiUpgradeCode)
        {
            byte[] hash = System.Security.Cryptography.SHA256.HashData(
                Encoding.UTF8.GetBytes("JollyBootstrapper:" + msiUpgradeCode));
            return new Guid(hash.AsSpan(0, 16));
        }
    }
}
