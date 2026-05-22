using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using 歌词便签.Models;

namespace 歌词便签.Services
{
    public class ReminderService : IDisposable
    {
        private readonly ObservableCollection<TodoItem> _items;
        private readonly Action<TodoItem> _onReminder;
        private DispatcherTimer? _timer;

        public ReminderService(ObservableCollection<TodoItem> items, Action<TodoItem> onReminder)
        {
            _items = items;
            _onReminder = onReminder;
            _timer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher);
            _timer.Tick += CheckReminders;
            Logger.Info("ReminderService", "Initialized");
            ScheduleNext();
        }

        public void ScheduleNext()
        {
            var next = GetNextReminderTime();
            if (next == null)
            {
                _timer?.Stop();
                Logger.Debug("ReminderService", "No pending reminders — timer stopped");
                return;
            }

            var delay = next.Value - DateTime.Now;
            if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;

            _timer?.Stop();
            if (_timer != null)
            {
                _timer.Interval = delay;
                _timer.Start();
            }
            Logger.Debug("ReminderService", $"Timer scheduled for {next.Value:HH:mm:ss}");
        }

        private DateTime? GetNextReminderTime()
        {
            var next = _items
                .Where(i => i.ReminderTime.HasValue && !i.IsReminded)
                .Select(i => i.ReminderTime!.Value)
                .DefaultIfEmpty(DateTime.MaxValue)
                .Min();
            return next == DateTime.MaxValue ? null : next;
        }

        private void CheckReminders(object? sender, EventArgs e)
        {
            try
            {
                var now = DateTime.Now;
                var dueItems = _items
                    .Where(i => i.ReminderTime.HasValue && !i.IsReminded && i.ReminderTime.Value <= now)
                    .ToList();

                if (dueItems.Count > 0)
                    Logger.Info("ReminderService", $"Checking reminders — {dueItems.Count} due");

                foreach (var item in dueItems)
                {
                    item.IsReminded = true;
                    _onReminder?.Invoke(item);
                }

                ScheduleNext();
            }
            catch (Exception ex)
            {
                Logger.Error("ReminderService", "CheckReminders failed", ex);
            }
        }

        public void Dispose()
        {
            Logger.Info("ReminderService", "Disposing — timer stopped");
            _timer?.Stop();
        }
    }
}
