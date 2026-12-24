using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace JollyTemplateAppCreator
{
    public static class DotNetPrerequisiteDetector
    {
        public sealed record Detection(string TargetFramework, string Runtime, string Architecture, string Explanation);

        public static Detection Inspect(string projectPath)
        {
            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException("Select an application .csproj first.", projectPath);
            }

            XDocument document = XDocument.Load(projectPath);
            string Get(string name) => document.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim() ?? "";
            string framework = Get("TargetFramework");
            if (string.IsNullOrEmpty(framework))
            {
                framework = Get("TargetFrameworks").Split(';')[0];
            }
            if (string.IsNullOrEmpty(framework) || framework.Contains("$(", StringComparison.Ordinal))
            {
                return new Detection("Unknown", "Manual verification required", "win-x64", "Target framework is not directly declared in this project. Check imported props and publish profiles.");
            }

            bool desktop = Get("UseWPF").Equals("true", StringComparison.OrdinalIgnoreCase) ||
                           Get("UseWindowsForms").Equals("true", StringComparison.OrdinalIgnoreCase);
            string runtime = desktop ? "Microsoft.WindowsDesktop.App" : "Microsoft.NETCore.App";
            string architecture = Get("RuntimeIdentifier");
            if (string.IsNullOrWhiteSpace(architecture)) architecture = "win-x64";
            return new Detection(framework, runtime, architecture,
                desktop ? "WPF/WinForms: framework-dependent deployments need the matching .NET Desktop Runtime."
                        : "Framework-dependent deployments need the matching .NET runtime. Verify any additional dependencies manually.");
        }
    }
}
