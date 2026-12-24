using System.IO;
using System.Security;
using System.Text;
using System.Xml.Linq;

namespace JollyTemplateAppCreator
{
    public static class InstallerProjectGenerator
    {
        public sealed class InstallerOptions
        {
            public bool GenerateBootstrapper { get; set; }
            public string? DotNetRuntimeInstallerPath { get; set; }
            public string? VcRuntimeInstallerPath { get; set; }
            public string? WebView2InstallerPath { get; set; }
            public bool StartMenuShortcut { get; set; } = true;
            public bool DesktopShortcut { get; set; }
            public bool SelfContained { get; set; } = true;
            public bool PerMachine { get; set; } = true;
            public bool AllowDirectorySelection { get; set; }
            public bool PreventDowngrades { get; set; } = true;
            public string WixVersion { get; set; } = "6.0.2";
            public string? IconPath { get; set; }
            public string? BannerPath { get; set; }
            public string? DialogPath { get; set; }
            public string? LicensePath { get; set; }
        }

        public static string? ResolveApplicationIcon(string applicationProjectPath, string? overrideIconPath = null)
        {
            if (!string.IsNullOrWhiteSpace(overrideIconPath))
            {
                return Path.GetFullPath(overrideIconPath);
            }

            if (!File.Exists(applicationProjectPath))
            {
                return null;
            }

            string projectDirectory = Path.GetDirectoryName(Path.GetFullPath(applicationProjectPath))!;
            XDocument project = XDocument.Load(applicationProjectPath);
            string? declaredIcon = project.Descendants()
                .FirstOrDefault(element => element.Name.LocalName == "ApplicationIcon")?.Value.Trim();

            if (!string.IsNullOrWhiteSpace(declaredIcon) && !declaredIcon.Contains("$(", StringComparison.Ordinal))
            {
                string candidate = Path.GetFullPath(Path.Combine(projectDirectory, declaredIcon.Replace('\\', Path.DirectorySeparatorChar)));
                if (File.Exists(candidate) && string.Equals(Path.GetExtension(candidate), ".ico", StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            foreach (string relativePath in new[] { "Resources/App.ico", "Assets/App.ico", "App.ico" })
            {
                string candidate = Path.Combine(projectDirectory, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        public static string AddToSolution(string solutionPath, string applicationProjectPath, string version,
            string manufacturer, bool desktopShortcut, bool selfContained) =>
            AddToSolution(solutionPath, applicationProjectPath, version, manufacturer,
                new InstallerOptions { DesktopShortcut = desktopShortcut, SelfContained = selfContained });

        public static string AddToSolution(string solutionPath, string applicationProjectPath, string version, string manufacturer, InstallerOptions options)
        {
            if (string.IsNullOrWhiteSpace(solutionPath))
            {
                throw new ArgumentException("Please select an existing Visual Studio solution.", nameof(solutionPath));
            }

            if (string.IsNullOrWhiteSpace(applicationProjectPath))
            {
                throw new ArgumentException("Please select an application .csproj file.", nameof(applicationProjectPath));
            }

            solutionPath = Path.GetFullPath(solutionPath);
            applicationProjectPath = Path.GetFullPath(applicationProjectPath);

            if (!File.Exists(solutionPath))
            {
                throw new FileNotFoundException("The selected solution does not exist.", solutionPath);
            }

            if (!File.Exists(applicationProjectPath))
            {
                throw new FileNotFoundException("The selected application project does not exist.", applicationProjectPath);
            }

            if (!applicationProjectPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Application project must be a .csproj file.", nameof(applicationProjectPath));
            }

            if (!solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase) &&
                !solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Solution must be .sln or .slnx.");
            }

            if (!Version.TryParse(version, out var parsedVersion) || parsedVersion.Build < 0 ||
                parsedVersion.Major > 255 || parsedVersion.Minor > 255 || parsedVersion.Build > 65535)
            {
                throw new ArgumentException("MSI version must be three or four numeric parts: major <= 255, minor <= 255, build <= 65535.");
            }

            var runtimeInfo = DotNetPrerequisiteDetector.Inspect(applicationProjectPath);
            if (runtimeInfo.TargetFramework == "Unknown")
            {
                throw new InvalidOperationException("Cannot determine the target framework. Resolve imported project properties before generating an installer.");
            }
            string name = Path.GetFileNameWithoutExtension(applicationProjectPath);
            string solutionDirectory = Path.GetDirectoryName(solutionPath)!;
            string installerDirectory = Path.Combine(solutionDirectory, name + ".Installer");
            if (Directory.Exists(installerDirectory))
            {
                throw new IOException("Installer directory already exists. Existing installer projects are never overwritten.");
            }

            if (options.GenerateBootstrapper && !options.SelfContained && string.IsNullOrWhiteSpace(options.DotNetRuntimeInstallerPath))
            {
                throw new ArgumentException("Select the official offline .NET runtime installer EXE to include in the bootstrapper.");
            }
            if (options.GenerateBootstrapper && !options.SelfContained && !File.Exists(options.DotNetRuntimeInstallerPath))
            {
                throw new FileNotFoundException("Runtime installer not found.", options.DotNetRuntimeInstallerPath);
            }
            if (!options.GenerateBootstrapper && (!string.IsNullOrWhiteSpace(options.VcRuntimeInstallerPath) ||
                !string.IsNullOrWhiteSpace(options.WebView2InstallerPath)))
            {
                throw new ArgumentException("VC++ and WebView2 prerequisites require a Burn Setup.exe bootstrapper.");
            }
            foreach (string? prerequisite in new[] { options.VcRuntimeInstallerPath, options.WebView2InstallerPath })
            {
                if (!string.IsNullOrWhiteSpace(prerequisite) && !File.Exists(prerequisite))
                {
                    throw new FileNotFoundException("Prerequisite installer not found.", prerequisite);
                }
            }
            string? effectiveIconPath = ResolveApplicationIcon(applicationProjectPath, options.IconPath);
            string relativeApplication = Path.GetRelativePath(installerDirectory, applicationProjectPath).Replace('/', '\\');
            string installerProject = Path.Combine(installerDirectory, name + ".Installer.wixproj");
            string relativeInstaller = Path.GetRelativePath(solutionDirectory, installerProject).Replace('\\', '/');
            string displayName = Escape(name);
            string company = Escape(string.IsNullOrWhiteSpace(manufacturer) ? name : manufacturer);
            string msiVersion = $"{parsedVersion.Major}.{parsedVersion.Minor}.{parsedVersion.Build}";
            // Stable across rebuilds of the same installer, including upgrades.
            Guid upgradeCode = CreateDeterministicGuid("JollyInstallerCreator:" + name + ":" +
                Path.GetFullPath(solutionPath).ToUpperInvariant());

            if (options.WixVersion != "6.0.2" && options.WixVersion != "7.0.1")
            {
                throw new ArgumentException("Select a supported WiX SDK version.");
            }
            string wixVersion = options.WixVersion;
            string uiPackage = options.AllowDirectorySelection
                ? $"<PackageReference Include=\"WixToolset.UI.wixext\" Version=\"{wixVersion}\" />" : "";
            string wixProject = $$"""
                <Project Sdk="WixToolset.Sdk/{{wixVersion}}">
                  <PropertyGroup>
                    <OutputType>Package</OutputType>
                    <Platform>x64</Platform>
                    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
                    <PublishDir>$(MSBuildProjectDirectory)\publish\</PublishDir>
                    <DefineConstants>PublishDir=$(PublishDir)</DefineConstants>
                  </PropertyGroup>
                  <ItemGroup>
                    {{uiPackage}}
                    <Compile Include="Package.wxs" />
                    <Compile Include="Files.wxs" />
                    {{(options.StartMenuShortcut || options.DesktopShortcut ? "<Compile Include=\"Shortcuts.wxs\" />" : "")}}
                    {{(!string.IsNullOrWhiteSpace(effectiveIconPath) ? "<Compile Include=\"Icons.wxs\" />" : "")}}
                    {{(options.AllowDirectorySelection && (!string.IsNullOrWhiteSpace(options.BannerPath) || !string.IsNullOrWhiteSpace(options.DialogPath) || !string.IsNullOrWhiteSpace(options.LicensePath)) ? "<Compile Include=\"Branding.wxs\" />" : "")}}
                  </ItemGroup>
                  <Target Name="PublishApplication" BeforeTargets="CoreCompile">
                    <Exec Command='dotnet publish &quot;$(MSBuildProjectDirectory)\{{Escape(relativeApplication)}}&quot; -c $(Configuration) -r win-x64 --self-contained {{options.SelfContained.ToString().ToLowerInvariant()}} -p:Platform=AnyCPU -o &quot;$(PublishDir)&quot;' />
                  </Target>
                </Project>
                """;

            string scope = options.PerMachine ? "perMachine" : "perUser";
            string installRoot = options.PerMachine ? "ProgramFiles64Folder" : "LocalAppDataFolder";
            string upgrade = options.PreventDowngrades
                ? "<MajorUpgrade DowngradeErrorMessage=\"A newer version is already installed.\" />"
                : "<MajorUpgrade AllowDowngrades=\"yes\" />";
            string uiNs = options.AllowDirectorySelection ? " xmlns:ui=\"http://wixtoolset.org/schemas/v4/wxs/ui\"" : "";
            string ui = options.AllowDirectorySelection ? "<ui:WixUI Id=\"WixUI_InstallDir\" InstallDirectory=\"INSTALLFOLDER\" />" : "";
            string shortcuts = (options.StartMenuShortcut || options.DesktopShortcut) ? "<ComponentRef Id=\"ApplicationShortcuts\" />" : "";
            string iconProperty = string.IsNullOrWhiteSpace(effectiveIconPath) ? "" : "<Property Id=\"ARPPRODUCTICON\" Value=\"AppIcon\" />";
            string package = $$"""
                <Wix xmlns="http://wixtoolset.org/schemas/v4/wxs"{{uiNs}}>
                  <Package Name="{{displayName}}" Manufacturer="{{company}}" Version="{{msiVersion}}"
                           UpgradeCode="{{upgradeCode}}" Scope="{{scope}}">
                    {{upgrade}}
                    {{iconProperty}}
                    {{ui}}
                    <MediaTemplate EmbedCab="yes" />
                    <StandardDirectory Id="{{installRoot}}">
                      <Directory Id="INSTALLFOLDER" Name="{{displayName}}" />
                    </StandardDirectory>
                    <StandardDirectory Id="ProgramMenuFolder" />
                    <StandardDirectory Id="DesktopFolder" />
                    <Feature Id="MainFeature" Title="{{displayName}}" Level="1">
                      <ComponentGroupRef Id="ApplicationFiles" />
                      {{shortcuts}}
                    </Feature>
                  </Package>
                </Wix>
                """;

            // Use WiX Files element to capture the complete publish directory recursively.
            string files = """
                <Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
                  <Fragment>
                    <ComponentGroup Id="ApplicationFiles" Directory="INSTALLFOLDER">
                      <Files Include="$(var.PublishDir)**" />
                    </ComponentGroup>
                  </Fragment>
                </Wix>
                """;

            // Shortcuts are separate from harvested application files to avoid duplicate file components.
            string shortcutXml = "";
            if (options.StartMenuShortcut || options.DesktopShortcut)
            {
                string menu = options.StartMenuShortcut ? $"<Shortcut Id=\"StartMenuShortcut\" Directory=\"ProgramMenuFolder\" Name=\"{displayName}\" Target=\"[INSTALLFOLDER]{displayName}.exe\" WorkingDirectory=\"INSTALLFOLDER\" />" : "";
                string desk = options.DesktopShortcut ? $"<Shortcut Id=\"DesktopShortcut\" Directory=\"DesktopFolder\" Name=\"{displayName}\" Target=\"[INSTALLFOLDER]{displayName}.exe\" WorkingDirectory=\"INSTALLFOLDER\" />" : "";
                shortcutXml = $"<Wix xmlns=\"http://wixtoolset.org/schemas/v4/wxs\"><Fragment><Component Id=\"ApplicationShortcuts\" Directory=\"ProgramMenuFolder\" Guid=\"*\">{menu}{desk}<RegistryValue Root=\"HKCU\" Key=\"Software\\{company}\\{displayName}\" Name=\"Shortcuts\" Type=\"integer\" Value=\"1\" KeyPath=\"yes\" /></Component></Fragment></Wix>";
            }
            foreach (string? asset in new[] { effectiveIconPath, options.BannerPath, options.DialogPath, options.LicensePath })
            {
                if (!string.IsNullOrWhiteSpace(asset) && !File.Exists(asset))
                {
                    throw new FileNotFoundException("Installer asset not found: " + asset);
                }
            }
            Directory.CreateDirectory(installerDirectory);
            try
            {
                File.WriteAllText(installerProject, wixProject, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(installerDirectory, "Package.wxs"), package, new UTF8Encoding(false));
                File.WriteAllText(Path.Combine(installerDirectory, "Files.wxs"), files, new UTF8Encoding(false));
                if (shortcutXml.Length > 0)
                {
                    File.WriteAllText(Path.Combine(installerDirectory, "Shortcuts.wxs"), shortcutXml, new UTF8Encoding(false));
                }
                string assets = Path.Combine(installerDirectory, "Assets");
                void CopyAsset(string? source, string target)
                {
                    if (string.IsNullOrWhiteSpace(source)) return;
                    if (!File.Exists(source)) throw new FileNotFoundException("Installer asset not found: " + source);
                    Directory.CreateDirectory(assets);
                    File.Copy(source, Path.Combine(assets, target));
                }
                CopyAsset(effectiveIconPath, "App.ico");
                CopyAsset(options.BannerPath, "Banner.bmp");
                CopyAsset(options.DialogPath, "Dialog.bmp");
                CopyAsset(options.LicensePath, "License.rtf");
                if (!string.IsNullOrWhiteSpace(effectiveIconPath))
                {
                    File.WriteAllText(Path.Combine(installerDirectory, "Icons.wxs"),
                        "<Wix xmlns=\"http://wixtoolset.org/schemas/v4/wxs\"><Fragment><Icon Id=\"AppIcon\" SourceFile=\"Assets\\App.ico\" /></Fragment></Wix>");
                }
                if (options.AllowDirectorySelection)
                {
                    string variables = "";
                    if (!string.IsNullOrWhiteSpace(options.BannerPath)) variables += "<WixVariable Id=\"WixUIBannerBmp\" Value=\"Assets\\Banner.bmp\" />";
                    if (!string.IsNullOrWhiteSpace(options.DialogPath)) variables += "<WixVariable Id=\"WixUIDialogBmp\" Value=\"Assets\\Dialog.bmp\" />";
                    if (!string.IsNullOrWhiteSpace(options.LicensePath)) variables += "<WixVariable Id=\"WixUILicenseRtf\" Value=\"Assets\\License.rtf\" />";
                    if (variables.Length > 0) File.WriteAllText(Path.Combine(installerDirectory, "Branding.wxs"),
                        "<Wix xmlns=\"http://wixtoolset.org/schemas/v4/wxs\"><Fragment>" + variables + "</Fragment></Wix>");
                }
                File.WriteAllText(Path.Combine(installerDirectory, "README.md"),
                    $"# {name} installer\n\nWiX SDK MSI project. Build on Windows with the .NET SDK and WiX NuGet packages available.\n\n" +
                    "The application is published before packaging. Increment the MSI version when shipping updates. " +
                    "Keep the UpgradeCode unchanged.\n\n" +
                    $"## Runtime prerequisites\n\nDetected target: {runtimeInfo.TargetFramework}\n\n" +
                    $"Runtime family: {runtimeInfo.Runtime}\n\n" +
                    (options.SelfContained
                        ? "The application is published self-contained for win-x64. Confirm native prerequisites separately.\n"
                        : "IMPORTANT: This MSI does NOT install the required .NET runtime. Install a compatible runtime before running the application, or create a prerequisite bootstrapper separately.\n") +
                    "VC++ Redistributable and WebView2 are not automatically detected or installed.\n",
                    new UTF8Encoding(false));

                // dotnet sln supports both .sln and .slnx and handles their configuration mappings.
                AddProjectToSolution(solutionPath, installerProject);
                if (options.GenerateBootstrapper)
                {
                    try
                    {
                        string bundleProject = WixBootstrapperGenerator.Generate(installerDirectory, name, manufacturer,
                            msiVersion, wixVersion, upgradeCode, installerProject, runtimeInfo,
                            options.SelfContained, options.DotNetRuntimeInstallerPath,
                            options.VcRuntimeInstallerPath, options.WebView2InstallerPath);
                        AddProjectToSolution(solutionPath, bundleProject);
                    }
                    catch
                    {
                        // Leave the MSI project intact if bundle generation fails; report the failure.
                        throw;
                    }
                }
                return installerProject;
            }
            catch
            {
                // Preserve generated projects if solution integration has already succeeded.
                // Avoid deleting a project that the solution now references.
                throw;
            }
        }

        private static void AddProjectToSolution(string solutionPath, string projectPath)
        {
            if (solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            {
                AddProjectToSlnx(solutionPath, projectPath);
                return;
            }

            // The CLI understands legacy .sln configuration mappings. Keep all
            // generated WiX projects in one logical folder instead of mirroring
            // their physical directories as nested solution folders.
            var startInfo = new System.Diagnostics.ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };
            foreach (string argument in new[]
            {
                "sln", solutionPath, "add", projectPath,
                "--solution-folder", "Installer"
            })
            {
                startInfo.ArgumentList.Add(argument);
            }

            using var process = System.Diagnostics.Process.Start(startInfo)
                ?? throw new IOException("Unable to start dotnet CLI.");
            string standardOutput = process.StandardOutput.ReadToEnd();
            string standardError = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                throw new IOException("dotnet sln add failed: " + standardError + standardOutput);
            }
        }

        private static void AddProjectToSlnx(string solutionPath, string projectPath)
        {
            XDocument document = XDocument.Load(solutionPath, LoadOptions.PreserveWhitespace);
            XElement solution = document.Root
                ?? throw new InvalidDataException("The .slnx file has no root element.");
            if (solution.Name.LocalName != "Solution")
            {
                throw new InvalidDataException("The selected file is not a .slnx solution.");
            }

            string solutionDirectory = Path.GetDirectoryName(solutionPath)!;
            string relativePath = Path.GetRelativePath(solutionDirectory, projectPath)
                .Replace('\\', '/');
            XNamespace ns = solution.Name.Namespace;

            // Remove only duplicate references to this project. Do not rewrite
            // existing application projects, unrelated folders or configurations.
            foreach (XElement project in solution.Descendants(ns + "Project")
                .Where(element => string.Equals(
                    NormalizeSolutionPath((string?)element.Attribute("Path")),
                    NormalizeSolutionPath(relativePath),
                    StringComparison.OrdinalIgnoreCase)).ToList())
            {
                project.Remove();
            }

            // Remove empty legacy solution folders created for the generated
            // installer paths, without touching unrelated solution folders.
            string installerPrefix = "/" + Path.GetFileName(
                Path.GetDirectoryName(projectPath)!.EndsWith("Bootstrapper", StringComparison.OrdinalIgnoreCase)
                    ? Path.GetDirectoryName(Path.GetDirectoryName(projectPath)!)!
                    : Path.GetDirectoryName(projectPath)!) + "/";
            foreach (XElement folder in solution.Elements(ns + "Folder")
                .Where(element =>
                {
                    string name = (string?)element.Attribute("Name") ?? string.Empty;
                    return name.StartsWith(installerPrefix, StringComparison.OrdinalIgnoreCase)
                        && !element.Elements().Any();
                }).ToList())
            {
                folder.Remove();
            }

            XElement? installerFolder = solution.Elements(ns + "Folder")
                .FirstOrDefault(element => string.Equals(
                    (string?)element.Attribute("Name"), "/Installer/",
                    StringComparison.OrdinalIgnoreCase));
            if (installerFolder == null)
            {
                installerFolder = new XElement(ns + "Folder", new XAttribute("Name", "/Installer/"));
                solution.Add(installerFolder);
            }

            // No explicit Type GUID or solution configuration mapping is needed
            // for WiX projects in .slnx; Visual Studio resolves the project type.
            installerFolder.Add(new XElement(ns + "Project",
                new XAttribute("Path", relativePath)));

            document.Save(solutionPath);
        }

        private static string NormalizeSolutionPath(string? path)
        {
            return (path ?? string.Empty).Replace('\\', '/').TrimStart('.', '/');
        }

        private static string Escape(string text) => SecurityElement.Escape(text) ?? string.Empty;

        private static Guid CreateDeterministicGuid(string input)
        {
            byte[] hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return new Guid(hash.AsSpan(0, 16));
        }
    }
}
