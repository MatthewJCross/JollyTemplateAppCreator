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
            OpenSolution.IsChecked = true;
            SetStatus("Ready");
        }

        private void About(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(this, "JollyTemplateAppCreator 1.0.0", "About");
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

        private void Create(object sender, RoutedEventArgs e)
        {
            try
            {
                var path = Generator.Create(
                    AppName.Text.Trim(),
                    Folder.Text.Trim(),
                    IconPath.Text.Trim(),
                    Engine.IsChecked == true,
                    Unsafe.IsChecked == true,
                    MulticolorHeading.IsChecked == true);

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
