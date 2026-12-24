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

    public enum ToolbarAppearance
    {
        Rounded,
        Flat,
        Icons
    }

    public enum WindowFrameAppearance
    {
        JollyCustom,
        StandardWindows
    }

    public enum ApplicationLayout
    {
        Standard,
        SplitView,
        Sidebar,
        Tabbed,
        Dashboard
    }

    public enum ApplicationTheme
    {
        Dark,
        Light
    }

    public sealed class StarterOptions
    {
        public ApplicationLayout Layout { get; set; } = ApplicationLayout.Standard;
        public ApplicationTheme Theme { get; set; } = ApplicationTheme.Dark;
        public bool StarterCommands { get; set; } = true;
        public ToolbarAppearance ToolbarStyle { get; set; } = ToolbarAppearance.Rounded;
        public WindowFrameAppearance WindowFrame { get; set; } = WindowFrameAppearance.JollyCustom;
        public bool PerformanceTiming { get; set; } = true;
        public bool MenuSeparators { get; set; } = true;
        public bool StatusMessage { get; set; } = true;
        public bool StatusProgress { get; set; } = true;
        public bool StatusDuration { get; set; }
        public bool StatusVersion { get; set; } = true;
        public ProjectTemplate Template { get; set; } = ProjectTemplate.WpfApplication;
        public int LogicalWidth { get; set; } = 640;
        public int LogicalHeight { get; set; } = 360;
        public bool StartFullscreen { get; set; }
        public bool Mvvm { get; set; } = true;
        public bool RecentFiles { get; set; } = true;
        public bool Notifications { get; set; } = true;
        public bool SingleInstance { get; set; }
        public bool Diagnostics { get; set; } = true;
        public bool GenerateTests { get; set; } = true;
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
        public static IReadOnlyList<string> Validate(string name, string folder, string icon, StarterOptions options)
        {
            var issues = new List<string>();
            if (string.IsNullOrWhiteSpace(name) || !Regex.IsMatch(name, @"^[A-Za-z_][A-Za-z0-9_]*$") || IsReservedKeyword(name))
                issues.Add("ERROR: Application name must be a valid, non-keyword C# identifier.");
            if (!Directory.Exists(folder))
                issues.Add("ERROR: Destination folder does not exist.");
            else if (!string.IsNullOrWhiteSpace(name) && (Directory.Exists(Path.Combine(folder, name)) || File.Exists(Path.Combine(folder, name))))
                issues.Add("ERROR: A project with that name already exists at the destination.");
            if (!string.IsNullOrWhiteSpace(icon) && (!File.Exists(icon) || !icon.EndsWith(".ico", StringComparison.OrdinalIgnoreCase)))
                issues.Add("ERROR: The selected application icon must be an existing .ico file.");
            if (!Version.TryParse(options.Version, out var version) || version.Build < 0)
                issues.Add("ERROR: Version must have at least three numeric components.");
            if (!Enum.IsDefined(options.Layout) || !Enum.IsDefined(options.Theme) || !Enum.IsDefined(options.ToolbarStyle) || !Enum.IsDefined(options.WindowFrame))
                issues.Add("ERROR: A layout, theme, toolbar or window-frame selection is invalid.");
            if (options.Template == ProjectTemplate.Jolly2DGame && (options.LogicalWidth < 320 || options.LogicalWidth > 1920 || options.LogicalHeight < 180 || options.LogicalHeight > 1080))
                issues.Add("ERROR: Game resolution is outside the supported range.");
            if (options.Template != ProjectTemplate.WpfApplication && options.Layout != ApplicationLayout.Standard)
                issues.Add("WARNING: Layout presets are currently supported for standard WPF applications only.");
            if (options.Template != ProjectTemplate.WpfApplication && options.StarterCommands)
                issues.Add("WARNING: Document commands are generated only for standard WPF applications.");
            if (options.SingleInstance && options.Template != ProjectTemplate.WpfApplication)
                issues.Add("INFO: Single-instance handling applies to all generated Windows application templates.");
            if (options.Mvvm && options.StarterCommands && options.Template == ProjectTemplate.WpfApplication && !options.Relay)
                issues.Add("INFO: MVVM document commands use WPF routed commands and do not require RelayCommand.");
            if (options.WindowState && !options.Settings)
                issues.Add("INFO: Window state persistence includes its own JSON settings service.");
            if (options.IncludeInstaller)
                issues.Add("INFO: Building the installer requires the appropriate WiX toolset on Windows.");
            if (issues.Count == 0)
                issues.Add("PASS: No configuration problems detected.");
            return issues;
        }

        private static string ApplyWindowFrame(string xaml, WindowFrameAppearance appearance)
        {
            if (appearance != WindowFrameAppearance.StandardWindows)
            {
                return xaml;
            }

            xaml = xaml.Replace("WindowStyle=\"None\"", "WindowStyle=\"SingleBorderWindow\"");
            xaml = System.Text.RegularExpressions.Regex.Replace(xaml,
                @"\s*<WindowChrome\.WindowChrome>.*?</WindowChrome\.WindowChrome>",
                string.Empty, System.Text.RegularExpressions.RegexOptions.Singleline);
            xaml = xaml.Replace("<RowDefinition Height=\"42\"/>", "<RowDefinition Height=\"0\"/>");
            // Retain named controls and command bindings in the collapsed title row.
            // This preserves generated code-behind without a second visible title bar.
            return xaml;
        }

        private static string LayoutMarkup(ApplicationLayout layout, bool commands, bool mvvm)
        {
            string editor = commands
                ? "<TextBox " + (mvvm ? "Text=\"{Binding DocumentText, UpdateSourceTrigger=PropertyChanged}\" " : "") + "x:Name=\"DocumentEditor\" AcceptsReturn=\"True\" AcceptsTab=\"True\" VerticalScrollBarVisibility=\"Auto\" HorizontalScrollBarVisibility=\"Auto\" TextWrapping=\"NoWrap\" FontFamily=\"Consolas\" FontSize=\"14\"/>"
                : "<Border Background=\"{DynamicResource WindowBrush}\"><TextBlock Text=\"Application content\" Foreground=\"{DynamicResource TextBrush}\" Margin=\"12\"/></Border>";
            return layout switch
            {
                ApplicationLayout.SplitView => "<Grid><Grid.ColumnDefinitions><ColumnDefinition Width=\"*\"/><ColumnDefinition Width=\"5\"/><ColumnDefinition Width=\"*\"/></Grid.ColumnDefinitions>" + editor + "<GridSplitter Grid.Column=\"1\" Width=\"5\" HorizontalAlignment=\"Stretch\"/><Border Grid.Column=\"2\" Background=\"{DynamicResource PanelBrush}\" Padding=\"12\"><TextBlock Text=\"Preview panel\" Foreground=\"{DynamicResource TextBrush}\"/></Border></Grid>",
                ApplicationLayout.Sidebar => "<DockPanel><ListBox DockPanel.Dock=\"Left\" Width=\"175\" Background=\"{DynamicResource PanelBrush}\"><ListBoxItem Content=\"Home\"/><ListBoxItem Content=\"Documents\"/><ListBoxItem Content=\"Settings\"/></ListBox>" + editor + "</DockPanel>",
                ApplicationLayout.Tabbed => "<TabControl><TabItem Header=\"Document 1\">" + editor + "</TabItem><TabItem Header=\"Document 2\"><TextBlock Text=\"Second document placeholder\" Margin=\"12\"/></TabItem></TabControl>",
                ApplicationLayout.Dashboard => "<Grid><Grid.RowDefinitions><RowDefinition Height=\"*\"/><RowDefinition Height=\"*\"/></Grid.RowDefinitions><Grid.ColumnDefinitions><ColumnDefinition Width=\"*\"/><ColumnDefinition Width=\"*\"/></Grid.ColumnDefinitions><GroupBox Header=\"Overview\" Margin=\"4\"><TextBlock Text=\"Summary\" Margin=\"8\"/></GroupBox><GroupBox Header=\"Activity\" Grid.Column=\"1\" Margin=\"4\"><TextBlock Text=\"Recent activity\" Margin=\"8\"/></GroupBox><GroupBox Header=\"Details\" Grid.Row=\"1\" Margin=\"4\">" + editor + "</GroupBox><GroupBox Header=\"Statistics\" Grid.Row=\"1\" Grid.Column=\"1\" Margin=\"4\"><TextBlock Text=\"Statistics panel\" Margin=\"8\"/></GroupBox></Grid>",
                _ => editor
            };
        }

        private static string ToolbarContent(ToolbarAppearance appearance, string text, string glyph)
        {
            return appearance == ToolbarAppearance.Icons
                ? $"<TextBlock Text=\"{glyph}\" FontSize=\"18\"/>"
                : $"<TextBlock Text=\"{text}\"/>";
        }

        public static string Create(string name, string folder, string icon, bool includeEngine, bool unsafeCode, bool multicolorHeading = false, bool includeAbout = true, StarterOptions? options = null)
        {
            options ??= new StarterOptions();
            bool gameTemplate = options.Template == ProjectTemplate.Jolly2DGame;
            includeEngine = includeEngine || options.Template == ProjectTemplate.Jolly2DApplication || gameTemplate;

            if (!Enum.IsDefined(options.Layout) || !Enum.IsDefined(options.Theme) || !Enum.IsDefined(options.ToolbarStyle) || !Enum.IsDefined(options.WindowFrame))
            {
                throw new ArgumentException("Select valid layout, theme, toolbar and window frame options.");
            }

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
                Write("App.xaml", Template("App").Replace("__THEME__", options.Theme.ToString()));
                Write("App.xaml.cs", Template("AppCode").Replace("__STARTUP__", (options.SingleInstance ? "            if (!Services.SingleInstanceService.TryAcquire()) { Shutdown(); return; }\n" : "") + (options.Exceptions ? "            Services.ExceptionService.Attach(this);\n" : "") + (options.Logging || options.LogViewer ? "            Services.Logger.Info(\"Application started\");" : "")));
                if (options.Mvvm)
                    Write("Core/ObservableObject.cs", Template("ObservableObject"));
                if (options.SingleInstance)
                    Write("Services/SingleInstanceService.cs", Template("SingleInstanceService"));
                if (options.RecentFiles)
                    Write("Services/RecentFilesService.cs", Template("RecentFilesService"));
                if (options.Notifications)
                    Write("Services/NotificationService.cs", Template("NotificationService"));
                if (options.Diagnostics)
                    Write("Services/DiagnosticsService.cs", Template("DiagnosticsService"));

                if (options.Relay)
                    Write("Core/RelayCommand.cs", Template("RelayCommand"));

                if (options.Async)
                    Write("Core/AsyncRelayCommand.cs", Template("AsyncRelayCommand"));

                if (options.Logging || options.LogViewer || options.PerformanceTiming)
                    Write("Services/Logger.cs", Template("Logger").Replace("__TIMER_FACTORY__", options.PerformanceTiming ? "public static OperationTimer TimeOperation(string name, TimeSpan? warningThreshold = null) => new(name, warningThreshold);" : ""));

                if (options.PerformanceTiming)
                    Write("Services/OperationTimer.cs", Template("OperationTimer"));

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
                Write("Themes/LightTheme.xaml", Template("LightTheme"));
                Write("Themes/ButtonTheme.xaml", Template("ButtonTheme"));
                Write("Themes/ToolbarTheme.xaml", Template("ToolbarTheme"));
                if (options.StarterCommands && !includeEngine)
                {
                    Write("Services/DocumentPreferences.cs", Template("DocumentPreferences").Replace("__THEME__", options.Theme.ToString()));
                }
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
                    Write("MainWindow.xaml", ApplyWindowFrame(Template(includeEngine ? "WindowEngine" : "Window"), options.WindowFrame).Replace("__LAYOUT_CONTENT__", includeEngine ? "" : LayoutMarkup(options.Layout, options.StarterCommands, options.Mvvm)).Replace("__COMMAND_BINDINGS__", (options.StarterCommands && !includeEngine) ? "<CommandBinding Command=\"{x:Static ApplicationCommands.New}\" Executed=\"NewDocument\"/><CommandBinding Command=\"{x:Static ApplicationCommands.Open}\" Executed=\"OpenDocument\"/><CommandBinding Command=\"{x:Static ApplicationCommands.Save}\" Executed=\"SaveDocument\"/><CommandBinding Command=\"{x:Static ApplicationCommands.SaveAs}\" Executed=\"SaveDocumentAs\"/><CommandBinding Command=\"{x:Static ApplicationCommands.Undo}\" Executed=\"UndoDocument\" CanExecute=\"CanUndoDocument\"/><CommandBinding Command=\"{x:Static ApplicationCommands.Redo}\" Executed=\"RedoDocument\" CanExecute=\"CanRedoDocument\"/>" : "").Replace("__THEME_BACKGROUND__", options.Theme == ApplicationTheme.Light ? "#F5F7FA" : "#10151C").Replace("__THEME_FOREGROUND__", options.Theme == ApplicationTheme.Light ? "#202A36" : "#E5EDF5").Replace("__MENU_SEPARATOR__", "").Replace("__SECTION_LINE__", options.MenuSeparators ? "BorderBrush=\"#506071\" BorderThickness=\"0,0,0,1\"" : "").Replace("__TOOLBAR_STYLE__", options.ToolbarStyle.ToString()).Replace("__OPEN_CONTENT__", ToolbarContent(options.ToolbarStyle, "Open", "📂")).Replace("__SAVE_CONTENT__", ToolbarContent(options.ToolbarStyle, "Save", "💾")).Replace("__UNDO_CONTENT__", ToolbarContent(options.ToolbarStyle, "Undo", "↶")).Replace("__REDO_CONTENT__", ToolbarContent(options.ToolbarStyle, "Redo", "↷")).Replace("__LOG_MENU__", (options.LogViewer ? "<MenuItem Header=\"Application log\" Click=\"ShowLog\"/>" : "") + (options.Diagnostics ? "<MenuItem Header=\"Export diagnostics...\" Click=\"ExportDiagnostics\"/>" : "")).Replace("__PROGRESS__", "<ProgressBar x:Name=\"StatusProgress\" Width=\"100\" Height=\"8\" Margin=\"12,0\" Visibility=\"Collapsed\"/>").Replace("__STATUS_HEIGHT__", options.Status && (options.StatusMessage || options.StatusProgress || options.StatusDuration || options.StatusVersion) ? "28" : "0").Replace("__STATUS_MESSAGE_VISIBILITY__", options.StatusMessage ? "Visible" : "Collapsed").Replace("__STATUS_PROGRESS_VISIBILITY__", options.StatusProgress && options.Status ? "Visible" : "Collapsed").Replace("__STATUS_DURATION_VISIBILITY__", options.StatusDuration ? "Visible" : "Collapsed").Replace("__STATUS_VERSION_VISIBILITY__", options.StatusVersion ? "Visible" : "Collapsed").Replace("__ABOUT_MENU__", includeAbout ? "                <MenuItem Header=\"_Help\">\n                    <MenuItem Header=\"_About\" Click=\"About\"/>\n                </MenuItem>" : string.Empty).Replace("__MENU_SEPARATOR__", ""));
                    Write("MainWindow.xaml.cs", Template(includeEngine ? "CodeEngine" : "Code").Replace("__COMMAND_CODE__", (options.StarterCommands && !includeEngine) ? (options.Mvvm ? Template("MvvmStarterCommands") : Template("StarterCommands")).Replace("__RECENT_FILES__", options.RecentFiles ? "new Services.RecentFilesService().Add(dialog.FileName);" : "") : "").Replace("__INIT__", (options.Mvvm ? "            DataContext = new ViewModels.MainViewModel();\n" : "") + (options.WindowState ? "            Services.WindowStateService.Attach(this);\n" : "") + (options.Status ? "            Services.StatusService.Changed += UpdateStatus;\n            Closed += (_, _) => Services.StatusService.Changed -= UpdateStatus;" : "") + (options.Status && options.StatusDuration ? "\n            var statusClock = System.Diagnostics.Stopwatch.StartNew();\n            var statusTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };\n            statusTimer.Tick += (_, _) => StatusDuration.Text = statusClock.Elapsed.ToString().Substring(3, 5);\n            statusTimer.Start();\n            Closed += (_, _) => statusTimer.Stop();" : "")).Replace("__EXTRA__", (options.LogViewer ? "        private void ShowLog(object sender, RoutedEventArgs e) => Services.LogViewer.Show(this);\n" : "") + (options.Diagnostics ? "        private void ExportDiagnostics(object sender, RoutedEventArgs e)\n        {\n            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = \"ZIP archive|*.zip\", FileName = \"diagnostics.zip\" };\n            if (dialog.ShowDialog(this) != true) return;\n            try { Services.DiagnosticsService.CreateReport(dialog.FileName); SetStatus(\"Diagnostics exported\"); }\n            catch (Exception ex) { MessageBox.Show(this, ex.Message, \"Diagnostics export failed\", MessageBoxButton.OK, MessageBoxImage.Error); }\n        }\n" : "") + (options.Status ? "        private void UpdateStatus(string message, double? progress)\n        {\n            SetStatus(message);\n            StatusProgress.Visibility = progress.HasValue && __PROGRESS_ENABLED__ ? Visibility.Visible : Visibility.Collapsed;\n            StatusProgress.Value = progress ?? 0;\n        }" : "")).Replace("__PROGRESS_ENABLED__", options.StatusProgress ? "true" : "false").Replace("__ABOUT_HANDLER__", includeAbout ? "        private void About(object sender, RoutedEventArgs e)\n        {\n            var dialog = new AboutWindow { Owner = this };\n            dialog.ShowDialog();\n        }" : string.Empty));
                }

                if (includeAbout)
                {
                    Write("AboutWindow.xaml", Template("AboutWindow").Replace("__ENGINE_INFO__", includeEngine ? "Rendering: Jolly2DEngine / DirectX" : "Rendering: WPF"));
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
                    Write("ViewModels/MainViewModel.cs", options.StarterCommands && !includeEngine ? Template("DocumentViewModel") : Template("ViewModel"));
                if (options.GenerateTests)
                {
                    var testName = name + ".Tests";
                    var testFolder = Path.Combine(stage, testName);
                    Directory.CreateDirectory(testFolder);
                    File.WriteAllText(Path.Combine(testFolder, testName + ".csproj"), Template("TestsProject").Replace("__APP_NAME__", name));
                    File.WriteAllText(Path.Combine(testFolder, "StarterTests.cs"), Template("StarterTests").Replace("__APP_NAME__", name));
                }

                Directory.CreateDirectory(Path.Combine(project, "Resources"));
                File.Copy(sourceIcon, Path.Combine(project, "Resources", "App.ico"));
                var solutionText = Template(gameTemplate ? "SolutionGame2D" : "Solution");
                if (options.GenerateTests)
                {
                    var testProjectEntry = "  <Project Path=\"" + name + ".Tests/" + name + ".Tests.csproj\" />\n";
                    solutionText = solutionText.Replace("</Solution>", testProjectEntry + "</Solution>");
                }
                File.WriteAllText(Path.Combine(stage, name + ".slnx"), solutionText);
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
