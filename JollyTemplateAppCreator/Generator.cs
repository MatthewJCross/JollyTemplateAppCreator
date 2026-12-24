using System.IO;
using System.Text.RegularExpressions;

namespace JollyTemplateAppCreator
{
    public enum ProjectTemplate
    {
        WpfApplication,
        Jolly2DApplication,
        Jolly2DGame
    }

    public sealed class StarterOptions
    {
        public ProjectTemplate Template { get; set; } = ProjectTemplate.WpfApplication;
        public int LogicalWidth { get; set; } = 640;
        public int LogicalHeight { get; set; } = 360;
        public bool StartFullscreen { get; set; }
        public bool Mvvm { get; set; } = true;
        public bool Relay { get; set; } = true;
        public bool Async { get; set; } = true;
        public bool Logging { get; set; } = true;
        public bool LogViewer { get; set; } = true;
        public bool Settings { get; set; } = true;
        public bool WindowState { get; set; } = true;
        public bool Exceptions { get; set; } = true;
        public bool Dialogs { get; set; } = true;
        public bool Status { get; set; } = true;
        public string Description { get; set; } = "A WPF desktop application.";
        public string Version { get; set; } = "1.0.0";
        public string Author { get; set; } = "";
        public string Company { get; set; } = "";
        public string Copyright { get; set; } = "";
        public bool IncludeInstaller { get; set; }
        public bool InstallerDesktopShortcut { get; set; }
        public bool InstallerSelfContained { get; set; } = true;
    }

    public static class Generator
    {
        public static string Create(string name, string folder, string icon, bool includeEngine, bool unsafeCode, bool multicolorHeading = false, bool includeAbout = true, StarterOptions? options = null)
        {
            options ??= new StarterOptions();
            bool gameTemplate = options.Template == ProjectTemplate.Jolly2DGame;
            includeEngine = includeEngine || options.Template == ProjectTemplate.Jolly2DApplication || gameTemplate;

            if (!Enum.IsDefined(options.Template))
            {
                throw new ArgumentException("Select a supported project template.");
            }

            if (gameTemplate && (options.LogicalWidth < 320 || options.LogicalWidth > 1920 || options.LogicalHeight < 180 || options.LogicalHeight > 1080))
            {
                throw new ArgumentException("Game resolution must be 320–1920 pixels wide and 180–1080 pixels high.");
            }

            if (!Version.TryParse(options.Version, out var version) || version.Build < 0 || version.Major > 65534 || version.Minor > 65534 || version.Build > 65534 || version.Revision > 65534)
            {
                throw new ArgumentException("Enter a valid three or four part version.");
            }

            string Xml(string value) => System.Security.SecurityElement.Escape(value) ?? "";
            if (!Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$") || IsReservedKeyword(name))
            {
                throw new ArgumentException("Use a valid C# project name, e.g. JollyExample.");
            }

            if (!Directory.Exists(folder))
            {
                throw new ArgumentException("Select an existing destination folder.");
            }

            var sourceIcon = string.IsNullOrWhiteSpace(icon) ? Path.Combine(AppContext.BaseDirectory, "Resources", "App.ico") : icon;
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
                    .Replace("__VERSION__", Xml(options.Version))
                    .Replace("__AUTHOR__", Xml(options.Author))
                    .Replace("__COMPANY__", Xml(options.Company))
                    .Replace("__COPYRIGHT__", Xml(string.IsNullOrWhiteSpace(options.Copyright) ? $"© {DateTime.Now.Year} {(string.IsNullOrWhiteSpace(options.Company) ? options.Author : options.Company)}. All rights reserved." : options.Copyright))
                    .Replace("__DESCRIPTION__", Xml(options.Description))
                    .Replace("__LOGICAL_WIDTH__", options.LogicalWidth.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    .Replace("__LOGICAL_HEIGHT__", options.LogicalHeight.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    .Replace("__START_FULLSCREEN__", options.StartFullscreen ? "true" : "false")
                    .Replace("__DIAGNOSTICS_ENABLED__", options.Status ? "true" : "false")
                    .Replace("__HEADING__", string.Join("\n                        ", HeadingParts(name, multicolorHeading).Select(part =>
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
                Write(name + ".csproj", Template(gameTemplate ? "ProjectGame2D" : includeEngine ? "ProjectEngine" : "Project").Replace("__UNSAFE__", unsafeCode ? "true" : "false"));
                Write("App.xaml", Template("App"));
                Write("App.xaml.cs", Template("AppCode").Replace("__STARTUP__", (options.Exceptions ? "            Services.ExceptionService.Attach(this);\n" : "") + (options.Logging || options.LogViewer ? "            Services.Logger.Info(\"Application started\");" : "")));
                if (options.Mvvm)
                    Write("Core/ObservableObject.cs", Template("ObservableObject"));

                if (options.Relay)
                    Write("Core/RelayCommand.cs", Template("RelayCommand"));

                if (options.Async)
                    Write("Core/AsyncRelayCommand.cs", Template("AsyncRelayCommand"));

                if (options.Logging || options.LogViewer)
                    Write("Services/Logger.cs", Template("Logger"));

                if (options.LogViewer)
                    Write("Services/LogViewer.cs", Template("LogViewer"));

                if (options.Settings || options.WindowState)
                    Write("Services/SettingsService.cs", Template("SettingsService"));

                if (options.WindowState)
                    Write("Services/WindowStateService.cs", Template("WindowStateService"));

                if (options.Dialogs)
                    Write("Services/DialogService.cs", Template("DialogService"));

                if (options.Status)
                    Write("Services/StatusService.cs", Template("StatusService"));

                if (options.Exceptions)
                    Write("Services/ExceptionService.cs", Template("ExceptionService").Replace("__REPORT__", options.Logging || options.LogViewer ? "Logger.Fatal(\"Unhandled exception\", exception);" : "System.Diagnostics.Debug.WriteLine(exception);"));

                Write("Themes/DarkTheme.xaml", Template("DarkTheme"));
                Write("Themes/ButtonTheme.xaml", Template("ButtonTheme"));
                if (gameTemplate)
                {
                    Write("MainWindow.xaml", Template("WindowGame2D"));
                    Write("MainWindow.xaml.cs", Template("CodeGame2D")
                        .Replace("__INIT__", (options.Mvvm ? "            DataContext = new ViewModels.MainViewModel();\n" : "") + (options.WindowState ? "            Services.WindowStateService.Attach(this);\n" : ""))
                        .Replace("__ABOUT_ACTION__", includeAbout ? "ShowAbout" : "null")
                        .Replace("__LOG_ACTION__", options.LogViewer ? "ShowLog" : "null")
                        .Replace("__ABOUT_HANDLER__", includeAbout ? "        private void ShowAbout()\n        {\n            var dialog = new AboutWindow { Owner = this };\n            dialog.ShowDialog();\n        }" : "")
                        .Replace("__LOG_HANDLER__", options.LogViewer ? "        private void ShowLog()\n        {\n            Services.LogViewer.Show(this);\n        }" : "")
                        .Replace("__REPORT__", options.Logging || options.LogViewer ? "Services.Logger.Error(\"Game error\", exception);" : "System.Diagnostics.Debug.WriteLine(exception);"));
                    Write("Game/GameHost.cs", Template("GameHost2D"));
                    Write("Game/GameControls.cs", Template("GameControls2D"));
                    Write("Game/GameConfiguration.cs", Template("GameConfiguration2D"));
                    Write("Game/GameDiagnostics.cs", Template("GameDiagnostics2D"));
                    Write("Game/FullscreenWindow.cs", Template("FullscreenWindow2D"));
                    Write("Game/" + name + "Game.cs", Template("Game2D"));
                    foreach (string directory in new[] { "Assets/Tilesets", "Assets/Sprites", "Assets/Backgrounds", "Assets/Music", "Assets/SoundEffects", "Assets/UI", "Levels" })
                    {
                        Write(directory + "/.gitkeep", "");
                    }
                    Write("Documentation/DesignJournal.md", Template("GameJournal2D"));
                }
                else
                {
                    Write("MainWindow.xaml", Template(includeEngine ? "WindowEngine" : "Window").Replace("__LOG_MENU__", options.LogViewer ? "<MenuItem Header=\"Application log\" Click=\"ShowLog\"/>" : "").Replace("__PROGRESS__", options.Status ? "<ProgressBar x:Name=\"StatusProgress\" Width=\"100\" Height=\"8\" Margin=\"12,0\" Visibility=\"Collapsed\"/>" : "").Replace("__ABOUT_MENU__", includeAbout ? "                <MenuItem Header=\"_Help\">\n                    <MenuItem Header=\"_About\" Click=\"About\"/>\n                </MenuItem>" : string.Empty));
                    Write("MainWindow.xaml.cs", Template(includeEngine ? "CodeEngine" : "Code").Replace("__INIT__", (options.Mvvm ? "            DataContext = new ViewModels.MainViewModel();\n" : "") + (options.WindowState ? "            Services.WindowStateService.Attach(this);\n" : "") + (options.Status ? "            Services.StatusService.Changed += UpdateStatus;\n            Closed += (_, _) => Services.StatusService.Changed -= UpdateStatus;" : "")).Replace("__EXTRA__", (options.LogViewer ? "        private void ShowLog(object sender, RoutedEventArgs e) => Services.LogViewer.Show(this);\n" : "") + (options.Status ? "        private void UpdateStatus(string message, double? progress)\n        {\n            SetStatus(message);\n            StatusProgress.Visibility = progress.HasValue ? Visibility.Visible : Visibility.Collapsed;\n            StatusProgress.Value = progress ?? 0;\n        }" : "")).Replace("__ABOUT_HANDLER__", includeAbout ? "        private void About(object sender, RoutedEventArgs e)\n        {\n            var dialog = new AboutWindow { Owner = this };\n            dialog.ShowDialog();\n        }" : string.Empty));
                }

                if (includeAbout)
                {
                    Write("AboutWindow.xaml", Template("AboutWindow").Replace("__DESCRIPTION__", "A WPF desktop application.").Replace("__ENGINE_INFO__", includeEngine ? "Rendering: Jolly2DEngine / DirectX" : "Rendering: WPF"));
                    Write("AboutWindow.xaml.cs", Template("AboutCode"));
                }

                if (includeEngine)
                {
                    if (!gameTemplate)
                    {
                        Write("Game/" + name + "Game.cs", Template("Game"));
                    }

                    var libraries = Path.Combine(AppContext.BaseDirectory, "Templates", "Libraries");
                    foreach (var file in Directory.EnumerateFiles(libraries, "*", SearchOption.AllDirectories))
                    {
                        var destination = Path.Combine(project, "Libraries", Path.GetRelativePath(libraries, file));
                        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                        File.Copy(file, destination);
                    }
                }

                if (options.Mvvm)
                    Write("ViewModels/MainViewModel.cs", Template("ViewModel"));

                Directory.CreateDirectory(Path.Combine(project, "Resources"));
                File.Copy(sourceIcon, Path.Combine(project, "Resources", "App.ico"));
                File.WriteAllText(Path.Combine(stage, name + ".slnx"), Template(gameTemplate ? "SolutionGame2D" : "Solution"));
                if (options.IncludeInstaller)
                {
                    InstallerProjectGenerator.AddToSolution(Path.Combine(stage, name + ".slnx"), Path.Combine(project, name + ".csproj"), options.Version, string.IsNullOrWhiteSpace(options.Company) ? options.Author : options.Company, options.InstallerDesktopShortcut, options.InstallerSelfContained);
                }

                if (gameTemplate)
                {
                    File.WriteAllText(Path.Combine(stage, ".editorconfig"), Template("EditorConfigGame2D"));
                }

                File.WriteAllText(Path.Combine(stage, ".gitignore"), Template("GitIgnore"));
                File.WriteAllText(Path.Combine(stage, "README.md"), gameTemplate ? Template("ReadmeGame2D") : $"# {name}\n\nWPF .NET 10 x64 starter application.\n" + (includeEngine ? "Jolly2DEngine binaries, shaders and game loop included.\n" : "") + (includeAbout ? "Help → About opens the application information dialog.\n" : ""));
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
