using System.IO;
using System.Text.RegularExpressions;

namespace JollyTemplateAppCreator
{
    public static class Generator
    {
        public static string Create(string name, string folder, string icon, bool includeEngine, bool unsafeCode, bool multicolorHeading = false)
        {
            if (!Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$") || IsReservedKeyword(name))
            {
                throw new ArgumentException("Use a valid C# project name, e.g. JollyExample.");
            }

            if (!Directory.Exists(folder))
            {
                throw new ArgumentException("Select an existing destination folder.");
            }

            var sourceIcon = string.IsNullOrWhiteSpace(icon)
                ? Path.Combine(AppContext.BaseDirectory, "Resources", "App.ico")
                : icon;

            if (!File.Exists(sourceIcon) || !sourceIcon.EndsWith(".ico", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Select an ICO file.");
            }

            var root = Path.Combine(folder, name);
            if (Directory.Exists(root) || File.Exists(root))
            {
                throw new IOException("Destination already exists; no files overwritten.");
            }

            var stage = Path.Combine(folder, ".jolly-" + Guid.NewGuid().ToString("N"));
            var project = Path.Combine(stage, name);

            string Template(string file)
            {
                return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Templates", file + ".txt"))
                    .Replace("__NS__", name)
                    .Replace("__NAME__", name)
                    .Replace("__HEADING__", string.Join("", HeadingParts(name, multicolorHeading).Select(part =>
                        $"<Run Text=\"{System.Security.SecurityElement.Escape(part.Text)}\" Foreground=\"{part.Color}\"/>")));
            }

            void Write(string relative, string value)
            {
                var path = Path.Combine(project, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, value);
            }

            try
            {
                Directory.CreateDirectory(project);

                Write(name + ".csproj", Template(includeEngine ? "ProjectEngine" : "Project")
                    .Replace("__UNSAFE__", unsafeCode ? "true" : "false"));

                Write("App.xaml", Template("App"));
                Write("App.xaml.cs", Template("AppCode"));
                Write("Themes/DarkTheme.xaml", Template("DarkTheme"));
                Write("Themes/ButtonTheme.xaml", Template("ButtonTheme"));
                Write("MainWindow.xaml", Template(includeEngine ? "WindowEngine" : "Window"));
                Write("MainWindow.xaml.cs", Template(includeEngine ? "CodeEngine" : "Code"));

                if (includeEngine)
                {
                    Write("Game/" + name + "Game.cs", Template("Game"));
                    var libraries = Path.Combine(AppContext.BaseDirectory, "Templates", "Libraries");

                    foreach (var file in Directory.EnumerateFiles(libraries, "*", SearchOption.AllDirectories))
                    {
                        var destination = Path.Combine(project, "Libraries", Path.GetRelativePath(libraries, file));
                        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                        File.Copy(file, destination);
                    }
                }

                Write("ViewModels/MainViewModel.cs", Template("ViewModel"));

                Directory.CreateDirectory(Path.Combine(project, "Resources"));
                File.Copy(sourceIcon, Path.Combine(project, "Resources", "App.ico"));

                File.WriteAllText(Path.Combine(stage, name + ".slnx"), Template("Solution"));
                File.WriteAllText(Path.Combine(stage, ".gitignore"), ".vs/\nbin/\nobj/\n*.user\n");
                File.WriteAllText(Path.Combine(stage, "README.md"),
                    $"# {name}\n\nWPF .NET 10 x64 starter application.\n" +
                    (includeEngine ? "Jolly2DEngine binaries, shaders and game loop included.\n" : ""));

                Directory.Move(stage, root);
                return Path.Combine(root, name + ".slnx");
            }
            finally
            {
                if (Directory.Exists(stage))
                {
                    Directory.Delete(stage, true);
                }
            }
        }

        public static IEnumerable<(string Text, string Color)> HeadingParts(string name, bool multicolor)
        {
            if (!multicolor)
            {
                yield return (name, "#50FF78");
                yield break;
            }

            string[] colors = ["#60E6A0", "#73A7FF", "#FFD166", "#FF7777"];
            var parts = Regex.Split(name, @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])");
            int index = 0;

            foreach (var part in parts)
            {
                if (part.Length == 0)
                {
                    continue;
                }

                yield return (part, colors[index % colors.Length]);
                index++;
            }
        }

        private static bool IsReservedKeyword(string name)
        {
            return (" abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while ").Contains(" " + name + " ", StringComparison.Ordinal);
        }
    }
}
