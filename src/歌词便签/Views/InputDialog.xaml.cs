using System.Windows;
using System.Windows.Input;

namespace 歌词便签.Views
{
    public partial class InputDialog : Window
    {
        public string? Result { get; private set; }

        public InputDialog(string title, string label, string defaultValue = "")
        {
            InitializeComponent();
            TitleText.Text = title;
            Title = title;
            LabelText.Text = label;
            InputBox.Text = defaultValue;
            InputBox.SelectAll();
            InputBox.Focus();
            ConfirmButton.IsEnabled = !string.IsNullOrEmpty(defaultValue);
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            Result = InputBox.Text;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && ConfirmButton.IsEnabled)
            {
                ConfirmButton_Click(sender, e);
                e.Handled = true;
            }
            if (e.Key == Key.Escape)
            {
                CancelButton_Click(sender, e);
                e.Handled = true;
            }
            UpdateConfirmButton();
        }

        private void InputBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            UpdateConfirmButton();
        }

        private void UpdateConfirmButton()
        {
            ConfirmButton.IsEnabled = !string.IsNullOrWhiteSpace(InputBox.Text);
        }
    }
}
