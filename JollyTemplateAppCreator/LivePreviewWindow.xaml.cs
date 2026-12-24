using System.Windows;
using System.Windows.Input;

namespace JollyTemplateAppCreator
{
    public partial class LivePreviewWindow : Window
    {
        private void ClosePreview(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        }

        public LivePreviewWindow()
        {
            InitializeComponent();
        }
    }
}
