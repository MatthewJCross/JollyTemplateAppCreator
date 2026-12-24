using System.IO;
using System.Windows.Controls;
using System.Windows;
using Microsoft.Win32;

namespace JollyTemplateAppCreator
{
    public partial class ExistingInstallerWindow : Window
    {
        public string? CreatedInstallerPath { get; private set; }

        public ExistingInstallerWindow(string manufacturer)
        {
            InitializeComponent();
            ManufacturerInput.Text = manufacturer;
        }

        private void BrowseSolution(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Visual Studio solution",
                Filter = "Visual Studio solutions|*.sln;*.slnx"
            };
            if (dialog.ShowDialog(this) == true)
            {
                SolutionPath.Text = dialog.FileName;
                RefreshProjects();
            }
        }


        private sealed class ProjectChoice
        {
            public string FullPath { get; init; } = string.Empty;
            public string DisplayName { get; init; } = string.Empty;
        }

        private void SolutionPathLostFocus(object sender, RoutedEventArgs e)
        {
            RefreshProjects();
        }

        private void RefreshProjects()
        {
            DiscoveredProjects.ItemsSource = null;
            string solution = SolutionPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(solution) || !File.Exists(solution))
            {
                ProjectDiscoveryStatus.Text = "Select an existing .sln or .slnx solution.";
                return;
            }

            try
            {
                var projects = SolutionProjectDiscovery.FindCSharpProjects(solution)
                    .Select(path => new ProjectChoice
                    {
                        FullPath = path,
                        DisplayName = Path.GetFileNameWithoutExtension(path) + " — " + Path.GetRelativePath(Path.GetDirectoryName(solution)!, path)
                    })
                    .ToArray();

                DiscoveredProjects.ItemsSource = projects;
                ProjectDiscoveryStatus.Text = projects.Length == 0
                    ? "No existing C# projects found in this solution. You can browse for a .csproj manually."
                    : $"Found {projects.Length} C# project(s). Select the application to package.";

                if (projects.Length == 1)
                {
                    DiscoveredProjects.SelectedIndex = 0;
                }
                else
                {
                    ProjectPath.Text = string.Empty;
                    SuggestProjectIcon();
                }
            }
            catch (Exception ex)
            {
                ProjectDiscoveryStatus.Text = "Unable to read solution: " + ex.Message;
            }
        }

        private void DiscoveredProjectChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DiscoveredProjects.SelectedItem is ProjectChoice project)
            {
                ProjectPath.Text = project.FullPath;
                DetectRuntime(sender, e);
                SuggestProjectIcon();
            }
        }

        private void SuggestProjectIcon()
        {
            string? icon = InstallerProjectGenerator.ResolveApplicationIcon(ProjectPath.Text.Trim());
            if (string.IsNullOrWhiteSpace(IconInput.Text) ||
                string.Equals(IconInput.Text, _suggestedIcon, StringComparison.OrdinalIgnoreCase))
            {
                IconInput.Text = icon ?? string.Empty;
            }

            _suggestedIcon = icon;
        }

        private string? _suggestedIcon;

        private void BrowseProject(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select application project",
                Filter = "C# project|*.csproj",
                InitialDirectory = File.Exists(SolutionPath.Text)
                    ? Path.GetDirectoryName(SolutionPath.Text)
                    : Environment.CurrentDirectory
            };
            if (dialog.ShowDialog(this) == true)
            {
                ProjectPath.Text = dialog.FileName;
                DetectRuntime(sender, e);
                SuggestProjectIcon();
            }
        }

        private void DetectRuntime(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = DotNetPrerequisiteDetector.Inspect(ProjectPath.Text.Trim());
                RuntimeDetails.Text = $"Target: {result.TargetFramework} | Runtime: {result.Runtime} | RID: {result.Architecture}\n{result.Explanation}";
            }
            catch (Exception ex)
            {
                RuntimeDetails.Text = "Detection unavailable: " + ex.Message;
            }
        }

        private void BrowseRuntimeInstaller(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select official Microsoft .NET runtime offline installer",
                Filter = "Executable installer|*.exe"
            };
            if (dialog.ShowDialog(this) == true)
            {
                RuntimeInstallerInput.Text = dialog.FileName;
            }
        }

        private void BrowseVcRuntimeInstaller(object sender, RoutedEventArgs e)
        {
            BrowseOptionalInstaller("Select Microsoft VC++ x64 redistributable", VcRuntimeInstallerInput);
        }

        private void BrowseWebView2Installer(object sender, RoutedEventArgs e)
        {
            BrowseOptionalInstaller("Select Microsoft WebView2 Evergreen standalone x64 installer", WebView2InstallerInput);
        }

        private void BrowseOptionalInstaller(string title, System.Windows.Controls.TextBox target)
        {
            var dialog = new OpenFileDialog { Title = title, Filter = "Executable installer|*.exe" };
            if (dialog.ShowDialog(this) == true)
            {
                target.Text = dialog.FileName;
            }
        }

        private void AddInstaller(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SolutionPath.Text))
                {
                    MessageBox.Show(this, "Please select a Visual Studio solution.", "Solution required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(ProjectPath.Text))
                {
                    MessageBox.Show(this, "Please select an application .csproj project.", "Application project required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                CreatedInstallerPath = InstallerProjectGenerator.AddToSolution(
                    SolutionPath.Text.Trim(), ProjectPath.Text.Trim(), VersionInput.Text.Trim(),
                    ManufacturerInput.Text.Trim(), new InstallerProjectGenerator.InstallerOptions
                    {
                        GenerateBootstrapper = BootstrapperInput.IsChecked == true,
                        DotNetRuntimeInstallerPath = RuntimeInstallerInput.Text.Trim(),
                        VcRuntimeInstallerPath = VcRuntimeInstallerInput.Text.Trim(),
                        WebView2InstallerPath = WebView2InstallerInput.Text.Trim(),
                        StartMenuShortcut = StartMenuInput.IsChecked == true,
                        DesktopShortcut = DesktopInput.IsChecked == true,
                        SelfContained = SelfContainedInput.IsChecked == true,
                        PerMachine = PerMachineInput.IsChecked == true,
                        PreventDowngrades = UpgradeInput.IsChecked == true,
                        AllowDirectorySelection = DirectoryInput.IsChecked == true,
                        WixVersion = ((System.Windows.Controls.ComboBoxItem)WixVersionInput.SelectedItem).Content.ToString()!,
                        IconPath = IconInput.Text.Trim(),
                        BannerPath = BannerInput.Text.Trim(),
                        DialogPath = DialogInput.Text.Trim(),
                        LicensePath = LicenseInput.Text.Trim()
                    });
                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Unable to add WiX installer",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
