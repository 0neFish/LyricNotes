using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace 歌词便签.Controls
{
    public enum ConfirmType
    {
        Danger,
        Info
    }

    public partial class ConfirmDialog : Window
    {
        public bool IsConfirmed { get; private set; }

        public ConfirmDialog(string title, string message, string confirmText = "确定",
            string cancelText = "取消", ConfirmType type = ConfirmType.Info, string icon = "")
        {
            InitializeComponent();
            TitleText.Text = title;
            MessageText.Text = message;
            IconText.Text = icon;
            ConfirmButton.Content = confirmText;
            CancelButton.Content = cancelText;

            var primaryBrush = TryFindResource("BrushPrimary") as Brush
                ?? new SolidColorBrush(Color.FromRgb(255, 181, 167));

            if (type == ConfirmType.Danger && primaryBrush is SolidColorBrush scb)
            {
                var c = scb.Color;
                ConfirmButton.Background = new SolidColorBrush(
                    Color.FromRgb(
                        (byte)(c.R * 0.75),
                        (byte)(c.G * 0.65),
                        (byte)(c.B * 0.65)));
            }
            else
            {
                ConfirmButton.Background = primaryBrush;
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = true;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ConfirmButton_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CancelButton_Click(sender, e);
                e.Handled = true;
            }
        }
    }
}
