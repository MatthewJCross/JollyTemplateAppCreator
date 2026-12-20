using JollyTemplateAppCreator;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace TemplateSmokeTest
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            string output = args.Length == 0
                ? Path.Combine(Path.GetTempPath(), "JollyTemplateSmoke-" + Guid.NewGuid().ToString("N"))
                : Path.GetFullPath(args[0]);
            Directory.CreateDirectory(output);

            foreach (ProjectTemplate kind in Enum.GetValues<ProjectTemplate>())
            {
                foreach (bool full in new[] { false, true })
                {
                    string name = "Test" + kind + (full ? "Full" : "Minimal");
                    StarterOptions options = new()
                    {
                        Template = kind,
                        Mvvm = full,
                        Relay = full,
                        Async = full,
                        Logging = full,
                        LogViewer = full,
                        Settings = full,
                        WindowState = full,
                        Exceptions = full,
                        Dialogs = full,
                        Status = full,
                        LogicalWidth = full ? 640 : 320,
                        LogicalHeight = full ? 360 : 180,
                        StartFullscreen = full,
                        Author = "Example & Co",
                        Description = "A test <project>"
                    };

                    string solution = Generator.Create(name, output, "", false, false, true, full, options);
                    string project = Path.Combine(output, name, name);
                    Require(File.Exists(solution), "Solution missing");
                    XDocument solutionXml = XDocument.Load(solution);
                    XElement? solutionProject = solutionXml.Root?.Element("Project");
                    XElement? mapping = solutionProject?.Element("Platform");
                    Require(solutionXml.Root?.Element("Configurations")?.Element("Platform")?.Attribute("Name")?.Value == "x64", "Solution x64 configuration missing");
                    Require(solutionProject?.Attribute("Path")?.Value == $"{name}/{name}.csproj", "Solution project path mismatch");
                    Require(mapping?.Attribute("Solution")?.Value == "*|x64" && mapping?.Attribute("Project")?.Value == "x64", "Explicit x64 project mapping missing");
                    XDocument projectXml = XDocument.Load(Path.Combine(project, name + ".csproj"));
                    Require(projectXml.Descendants("Platforms").SingleOrDefault()?.Value == "x64", "Project x64 platform missing");
                    Require(projectXml.Descendants("PlatformTarget").SingleOrDefault()?.Value == "x64", "Project x64 target missing");
                    Require(projectXml.Descendants("OutputType").SingleOrDefault()?.Value == "WinExe", "Windows executable output missing");
                    bool engine = kind != ProjectTemplate.WpfApplication;
                    bool game = kind == ProjectTemplate.Jolly2DGame;
                    Require(File.Exists(Path.Combine(project, "Libraries", "Jolly2DEngine.dll")) == engine, "Engine mismatch");
                    Require(File.Exists(Path.Combine(project, "Game", "GameHost.cs")) == game, "Game shell mismatch");
                    Require(File.Exists(Path.Combine(project, "AboutWindow.xaml")) == full, "About mismatch");
                    Require(File.Exists(Path.Combine(project, "Core", "ObservableObject.cs")) == full, "MVVM mismatch");

                    if (game)
                    {
                        Require(Directory.Exists(Path.Combine(project, "Assets", "Music")), "Asset folders missing");
                        Require(File.Exists(Path.Combine(project, "Documentation", "DesignJournal.md")), "Journal missing");
                        string config = File.ReadAllText(Path.Combine(project, "Game", "GameConfiguration.cs"));
                        Require(config.Contains($"LogicalWidth = {options.LogicalWidth};"), "Resolution not substituted");
                        Require(config.Contains("StartFullscreen = " + (full ? "true" : "false")), "Fullscreen not substituted");
                    }

                    foreach (string file in Directory.EnumerateFiles(project, "*", SearchOption.AllDirectories))
                    {
                        string extension = Path.GetExtension(file);

                        if (extension is ".cs" or ".xaml" or ".csproj" or ".md")
                        {
                            Require(!Regex.IsMatch(File.ReadAllText(file), @"__[A-Z][A-Z_]+__"), $"Unexpanded token: {file}");
                        }

                        if (extension is ".xaml" or ".csproj")
                        {
                            XDocument.Load(file);
                        }
                    }

                    Console.WriteLine($"PASS {name}");
                }
            }

            try
            {
                Generator.Create("TestJolly2DGameFull", output, "", false, false, options: new StarterOptions { Template = ProjectTemplate.Jolly2DGame });
                throw new InvalidOperationException("Existing project was overwritten.");
            }
            catch (IOException)
            {
                Console.WriteLine("PASS destination protection");
            }

            try
            {
                Generator.Create("InvalidResolution", output, "", false, false, options: new StarterOptions { Template = ProjectTemplate.Jolly2DGame, LogicalWidth = 0 });
                throw new InvalidOperationException("Invalid resolution was accepted.");
            }
            catch (ArgumentException)
            {
                Console.WriteLine("PASS invalid resolution rejected");
            }

            Console.WriteLine("Generated samples: " + output);
            return 0;
        }

        private static void Require(bool valid, string message)
        {
            if (!valid)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
