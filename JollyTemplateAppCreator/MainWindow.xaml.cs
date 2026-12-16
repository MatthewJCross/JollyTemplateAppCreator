using System.Windows;
using System.Windows.Input;

namespace JollyTemplateAppCreator
{
    public partial class MainWindow : Window
    {


        public MainWindow()
        {
            InitializeComponent();
            StateChanged += MainWindow_StateChanged;
            UpdateWindowButtons();
            HeadingChanged(this, new RoutedEventArgs());
        }



        #region Window Commands
        private void CommandBinding_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = true;
            e.Handled = true;
        }

        private void CommandBinding_Executed_Close(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.CloseWindow(this);
        }

        private void CommandBinding_Executed_Minimize(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.MinimizeWindow(this);
        }

        private void CommandBinding_Executed_Maximize(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.MaximizeWindow(this);
        }

        private void CommandBinding_Executed_Restore(object sender, ExecutedRoutedEventArgs e)
        {
            SystemCommands.RestoreWindow(this);
        }
        #endregion

        #region Window State
        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            UpdateWindowButtons();
        }

        private void UpdateWindowButtons()
        {
            if (WindowState == WindowState.Maximized)
            {
                MaximizeButton.Visibility = Visibility.Collapsed;
                RestoreButton.Visibility = Visibility.Visible;
            }
            else
            {
                MaximizeButton.Visibility = Visibility.Visible;
                RestoreButton.Visibility = Visibility.Collapsed;
            }
        }
        #endregion

        #region Status Bar
        public void SetStatus(string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => SetStatus(message));
                return;
            }

            StatusText.Text = message;
        }
        #endregion

        private void HeadingChanged(object sender, RoutedEventArgs e)
        {
            if (HeadingPreview is null || AppName is null || MulticolorHeading is null)
            {
                return;
            }

            HeadingPreview.Inlines.Clear();
            foreach (var part in Generator.HeadingParts(AppName.Text, MulticolorHeading.IsChecked == true))
            {
                HeadingPreview.Inlines.Add(new System.Windows.Documents.Run(part.Text)
                {
                    Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(part.Color)!
                });
            }
        }

        private void ResetForm(object sender, RoutedEventArgs e)
        {
            AppName.Text = "JollyNewApplication";
            Folder.Clear();
            IconPath.Clear();
            Engine.IsChecked = false;
            Unsafe.IsChecked = false;
            MulticolorHeading.IsChecked = true;
            IncludeAbout.IsChecked = true;
            OpenSolution.IsChecked = true;
            OptMvvm.IsChecked = true;
            OptRelay.IsChecked = true;
            OptAsync.IsChecked = true;
            OptLogging.IsChecked = true;
            OptLogViewer.IsChecked = true;
            OptSettings.IsChecked = true;
            OptWindowState.IsChecked = true;
            OptExceptions.IsChecked = true;
            OptDialogs.IsChecked = true;
            OptStatus.IsChecked = true;
            DescriptionBox.Text = "A WPF desktop application.";
            AuthorBox.Clear();
            VersionBox.Text = "1.0.0";
            SetStatus("Ready");
        }

        private void About(object sender, RoutedEventArgs e)
        {
            var dialog = new AboutWindow
            {
                Owner = this
            };

            dialog.ShowDialog();
        }

        private void BrowseFolder(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog();
            if (dialog.ShowDialog() == true)
            {
                Folder.Text = dialog.FolderName;
            }
        }

        private void BrowseIcon(object sender, RoutedEventArgs e)
        {
            Pick(IconPath, "Icon files|*.ico");
        }

        private static void Pick(System.Windows.Controls.TextBox box, string filter)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = filter
            };

            if (dialog.ShowDialog() == true)
            {
                box.Text = dialog.FileName;
            }
        }

        private StarterOptions ReadOptions()
        {
            return new StarterOptions
            {
                Mvvm = OptMvvm.IsChecked == true,
                Relay = OptRelay.IsChecked == true,
                Async = OptAsync.IsChecked == true,
                Logging = OptLogging.IsChecked == true,
                LogViewer = OptLogViewer.IsChecked == true,
                Settings = OptSettings.IsChecked == true,
                WindowState = OptWindowState.IsChecked == true,
                Exceptions = OptExceptions.IsChecked == true,
                Dialogs = OptDialogs.IsChecked == true,
                Status = OptStatus.IsChecked == true,
                Description = DescriptionBox.Text,
                Author = AuthorBox.Text,
                Version = VersionBox.Text
            };
        }

        private void SaveProfile(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON profile|*.json"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                System.IO.File.WriteAllText(dialog.FileName, System.Text.Json.JsonSerializer.Serialize(ReadOptions(), new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                }));
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
            }
        }

        private void LoadProfile(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JSON profile|*.json"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var options = System.Text.Json.JsonSerializer.Deserialize<StarterOptions>(System.IO.File.ReadAllText(dialog.FileName)) ?? new StarterOptions();
                OptMvvm.IsChecked = options.Mvvm;
                OptRelay.IsChecked = options.Relay;
                OptAsync.IsChecked = options.Async;
                OptLogging.IsChecked = options.Logging;
                OptLogViewer.IsChecked = options.LogViewer;
                OptSettings.IsChecked = options.Settings;
                OptWindowState.IsChecked = options.WindowState;
                OptExceptions.IsChecked = options.Exceptions;
                OptDialogs.IsChecked = options.Dialogs;
                OptStatus.IsChecked = options.Status;
                DescriptionBox.Text = options.Description;
                AuthorBox.Text = options.Author;
                VersionBox.Text = options.Version;
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
            }
        }

        private void Create(object sender, RoutedEventArgs e)
        {
            try
            {
                var path = Generator.Create(AppName.Text.Trim(), Folder.Text.Trim(), IconPath.Text.Trim(), Engine.IsChecked == true, Unsafe.IsChecked == true, MulticolorHeading.IsChecked == true, IncludeAbout.IsChecked == true, ReadOptions());
                StatusText.Text = "Created: " + path;
                if (OpenSolution.IsChecked == true)
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path)
                    {
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = ex.Message;
                MessageBox.Show(this, ex.Message, "Application creator");
            }
        }
    }
}
