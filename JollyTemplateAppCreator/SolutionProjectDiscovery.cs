using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace JollyTemplateAppCreator
{
    internal static class SolutionProjectDiscovery
    {
        public static IReadOnlyList<string> FindCSharpProjects(string solutionPath)
        {
            if (string.IsNullOrWhiteSpace(solutionPath) || !File.Exists(solutionPath))
            {
                return Array.Empty<string>();
            }

            string solutionDirectory = Path.GetDirectoryName(Path.GetFullPath(solutionPath))!;
            var paths = new List<string>();

            if (solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
            {
                var document = XDocument.Load(solutionPath);
                foreach (var project in document.Descendants().Where(element => element.Name.LocalName == "Project"))
                {
                    string? relativePath = (string?)project.Attribute("Path");
                    AddProject(relativePath);
                }
            }
            else if (solutionPath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string line in File.ReadLines(solutionPath))
                {
                    // Standard solution project declaration: Project("{...}") = "Name", "path.csproj", "{...}"
                    if (!line.TrimStart().StartsWith("Project(", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    MatchCollection quoted = Regex.Matches(line, "\"([^\"]*)\"");
                    if (quoted.Count >= 3)
                    {
                        AddProject(quoted[2].Groups[1].Value);
                    }
                }
            }

            return paths.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();

            void AddProject(string? relativePath)
            {
                if (string.IsNullOrWhiteSpace(relativePath) || !relativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                string absolutePath = Path.GetFullPath(Path.Combine(solutionDirectory, relativePath.Replace('\\', Path.DirectorySeparatorChar)));
                if (File.Exists(absolutePath))
                {
                    paths.Add(absolutePath);
                }
            }
        }
    }
}
