using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JollyTemplateAppCreator
{
    public partial class LivePreviewControl : UserControl
    {
        public LivePreviewControl()
        {
            InitializeComponent();
        }

        public void UpdatePreview(string title, int toolbarStyle, bool separators, bool status,
            bool message, bool progress, bool duration, bool version, string appVersion, int template, int windowFrame, int layout = 0, int theme = 0)
        {
            PreviewTitle.Text = string.IsNullOrWhiteSpace(title) ? "New application" : title;
            TitleBorder.Background = windowFrame == 1 ? Brushes.WhiteSmoke : new SolidColorBrush(Color.FromRgb(32, 43, 57));
            PreviewTitle.Foreground = windowFrame == 1 ? Brushes.Black : Brushes.WhiteSmoke;
            ContentHint.Text = template == 0 ? (layout switch { 1 => "Source  |  Preview", 2 => "Navigation  |  Content", 3 => "Document 1  |  Document 2", 4 => "Overview  |  Activity  |  Statistics", _ => "Main application content" }) : template == 2 ? "Jolly2D game surface" :
                template == 1 ? "Jolly2D DirectX view" : "Main application content";
            var panel = theme == 1 ? new SolidColorBrush(Color.FromRgb(244, 247, 250)) : new SolidColorBrush(Color.FromRgb(32, 43, 57));
            var foreground = theme == 1 ? Brushes.Black : Brushes.WhiteSmoke;
            if (windowFrame != 1)
            {
                TitleBorder.Background = panel;
                PreviewTitle.Foreground = foreground;
            }
            MenuBorder.Background = panel;
            ToolbarBorder.Background = panel;
            StatusBorder.Background = panel;
            PreviewContentArea.Background = theme == 1 ? Brushes.WhiteSmoke : new SolidColorBrush(Color.FromRgb(16, 25, 35));
            ContentHint.Foreground = theme == 1 ? Brushes.DarkSlateGray : new SolidColorBrush(Color.FromRgb(128, 149, 169));
            var line = new SolidColorBrush(Color.FromRgb(80, 96, 113));
            var thickness = separators ? new Thickness(0, 0, 0, 1) : new Thickness(0);
            TitleBorder.BorderBrush = line;
            TitleBorder.BorderThickness = thickness;
            MenuBorder.BorderThickness = thickness;
            ToolbarBorder.BorderThickness = thickness;
            StatusBorder.BorderThickness = separators ? new Thickness(0, 1, 0, 0) : new Thickness(0);

            ToolbarButtons.Children.Clear();
            var captions = toolbarStyle == 2
                ? new[] { "📂", "💾", "↶", "↷" }
                : new[] { "Open", "Save", "Undo", "Redo" };
            for (int i = 0; i < captions.Length; i++)
            {
                var button = new Border
                {
                    CornerRadius = new CornerRadius(toolbarStyle == 0 ? 7 : 1),
                    BorderBrush = toolbarStyle == 0 ? line : Brushes.Transparent,
                    BorderThickness = toolbarStyle == 0 ? new Thickness(1) : new Thickness(0),
                    Background = toolbarStyle == 1 ? new SolidColorBrush(Color.FromRgb(48, 57, 70)) : Brushes.Transparent,
                    Padding = toolbarStyle == 2 ? new Thickness(4, 2, 4, 2) : new Thickness(9, 3, 9, 3),
                    Margin = new Thickness(0, 0, toolbarStyle == 1 ? 2 : 5, 0),
                    Child = new TextBlock { Text = captions[i], Foreground = foreground }
                };
                ToolbarButtons.Children.Add(button);
            }

            StatusBorder.Visibility = status && (message || progress || duration || version)
                ? Visibility.Visible : Visibility.Collapsed;
            MessageLabel.Visibility = message ? Visibility.Visible : Visibility.Collapsed;
            ProgressLabel.Visibility = progress ? Visibility.Visible : Visibility.Collapsed;
            DurationLabel.Visibility = duration ? Visibility.Visible : Visibility.Collapsed;
            VersionLabel.Visibility = version ? Visibility.Visible : Visibility.Collapsed;
            VersionLabel.Text = "Version " + appVersion;
        }
    }
}
