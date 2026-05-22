using System;
using System.Linq;
using System.Windows;
using 歌词便签.Controls;
using 歌词便签.Models;

namespace 歌词便签.Views
{
    public partial class ReminderWindow : Window
    {
        public DateTime? SelectedDateTime { get; private set; }
        public bool IsRemoved { get; private set; }

        public ReminderWindow(DateTime? existingReminder = null)
        {
            InitializeComponent();

            DatePicker.DisplayDateStart = DateTime.Today;
            HourCombo.ItemsSource = Enumerable.Range(0, 24).Select(h => h.ToString("D2")).ToList();
            MinuteCombo.ItemsSource = Enumerable.Range(0, 60).Select(m => m.ToString("D2")).ToList();

            if (existingReminder.HasValue)
            {
                DatePicker.SelectedDate = existingReminder.Value.Date;
                HourCombo.SelectedIndex = existingReminder.Value.Hour;
                MinuteCombo.SelectedIndex = existingReminder.Value.Minute;
                RemoveButton.Visibility = Visibility.Visible;
            }
            else
            {
                DatePicker.SelectedDate = DateTime.Today;
            }
        }

        private void ConfirmButton_Click(object sender, RoutedEventArgs e)
        {
            if (!DatePicker.SelectedDate.HasValue)
            {
                var dlg = new ConfirmDialog("提示", "请选择日期", "确定", "", ConfirmType.Info, "📅")
                {
                    Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                dlg.ShowDialog();
                return;
            }

            var date = DatePicker.SelectedDate.Value;
            var hour = HourCombo.SelectedIndex >= 0 ? HourCombo.SelectedIndex : 8;
            var minute = MinuteCombo.SelectedIndex >= 0 ? MinuteCombo.SelectedIndex : 0;

            SelectedDateTime = date.AddHours(hour).AddMinutes(minute);

            if (SelectedDateTime <= DateTime.Now)
            {
                var dlg = new ConfirmDialog("提示", "提醒时间必须是将来的时间", "确定", "", ConfirmType.Info, "⏰")
                {
                    Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                dlg.ShowDialog();
                return;
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            IsRemoved = true;
            DialogResult = true;
            Close();
        }
    }
}
