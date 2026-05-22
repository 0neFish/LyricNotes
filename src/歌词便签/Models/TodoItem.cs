using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace 歌词便签.Models
{
    public class TodoItem : INotifyPropertyChanged
    {
        private string _content = string.Empty;
        private bool _isCompleted;
        private DateTime? _reminderTime;
        private bool _isReminded;
        private bool _isExpanded;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ObservableCollection<SubTask> SubTasks { get; set; } = new();

        public TodoItem()
        {
            SubTasks.CollectionChanged += OnSubTaskCollectionChanged;
        }

        private void OnSubTaskCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (SubTask sub in e.NewItems)
                    sub.PropertyChanged += OnSubTaskPropertyChanged;
            }
            if (e.OldItems != null)
            {
                foreach (SubTask sub in e.OldItems)
                    sub.PropertyChanged -= OnSubTaskPropertyChanged;
            }
            RefreshStats();
        }

        private void OnSubTaskPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SubTask.IsCompleted))
                RefreshStats();
        }

        public void RefreshStats()
        {
            OnPropertyChanged(nameof(HasSubTasks));
            OnPropertyChanged(nameof(CompletedSubTaskCount));
            OnPropertyChanged(nameof(SubTaskSummary));
            OnPropertyChanged(nameof(SubTaskProgress));
        }

        public string Content
        {
            get => _content;
            set
            {
                if (_content != value)
                {
                    _content = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted != value)
                {
                    _isCompleted = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsNotCompleted));
                }
            }
        }

        public bool IsNotCompleted => !IsCompleted;

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(ExpandIcon));
                }
            }
        }

        public string ExpandIcon => IsExpanded ? "▾" : "▸";

        public bool HasSubTasks => SubTasks.Count > 0;

        public int CompletedSubTaskCount => SubTasks.Count(s => s.IsCompleted);

        public string SubTaskSummary => HasSubTasks ? $"{CompletedSubTaskCount}/{SubTasks.Count}" : "";

        public double SubTaskProgress => HasSubTasks ? (double)CompletedSubTaskCount / SubTasks.Count : 0.0;

        public DateTime? ReminderTime
        {
            get => _reminderTime;
            set
            {
                if (_reminderTime != value)
                {
                    _reminderTime = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasReminder));
                    OnPropertyChanged(nameof(ReminderDisplay));
                }
            }
        }

        public bool HasReminder => ReminderTime.HasValue;

        public string ReminderDisplay
        {
            get
            {
                if (!ReminderTime.HasValue) return "";
                return ReminderTime.Value.ToString("MM/dd HH:mm");
            }
        }

        public bool IsReminded
        {
            get => _isReminded;
            set
            {
                if (_isReminded != value)
                {
                    _isReminded = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
