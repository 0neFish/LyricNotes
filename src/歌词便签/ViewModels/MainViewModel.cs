using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using 歌词便签.Models;
using 歌词便签.Services;

namespace 歌词便签.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly DataService _dataService;
        private readonly Action<TodoItem> _onReminderFired;
        private ICollectionView? _collectionView;

        [ObservableProperty]
        private ObservableCollection<TodoItem> _todoItems = new();

        [ObservableProperty]
        private bool _isPinned;

        [ObservableProperty]
        private string _currentThemeName = "🌸 樱花粉";

        [ObservableProperty]
        private string _searchText = "";

        [ObservableProperty]
        private string _statusText = "";

        [ObservableProperty]
        private bool _isAllChecked = true;

        [ObservableProperty]
        private bool _isActiveChecked = false;

        [ObservableProperty]
        private bool _isDoneChecked = false;

        [ObservableProperty]
        private bool _showEmptyHint = false;

        public MainViewModel(DataService dataService, Action<TodoItem> onReminderFired)
        {
            _dataService = dataService;
            _onReminderFired = onReminderFired;
            _collectionView = CollectionViewSource.GetDefaultView(_todoItems);
            _collectionView.Filter = FilterPredicate;
        }

        private bool FilterPredicate(object obj)
        {
            if (obj is not TodoItem todo) return false;

            if (!string.IsNullOrEmpty(SearchText) &&
                !todo.Content.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                return false;

            if (IsActiveChecked && todo.IsCompleted) return false;
            if (IsDoneChecked && !todo.IsCompleted) return false;

            return true;
        }

        public ICollectionView? CollectionView => _collectionView;

        partial void OnSearchTextChanged(string value) => RefreshFilter();
        partial void OnIsAllCheckedChanged(bool value) { if (value) { IsActiveChecked = false; IsDoneChecked = false; } RefreshFilter(); }
        partial void OnIsActiveCheckedChanged(bool value) { if (value) { IsAllChecked = false; IsDoneChecked = false; } RefreshFilter(); }
        partial void OnIsDoneCheckedChanged(bool value) { if (value) { IsAllChecked = false; IsActiveChecked = false; } RefreshFilter(); }

        [RelayCommand]
        private void AddItem(string content)
        {
            if (string.IsNullOrWhiteSpace(content)) return;
            var item = new TodoItem { Content = content.Trim() };
            AttachItemEvents(item);
            TodoItems.Insert(0, item);
            RefreshFilter();
            UpdateStatusText();
            Logger.Info("MainViewModel", $"Item added: id={item.Id[..8]}");
        }

        [RelayCommand]
        private void DeleteItem(TodoItem item)
        {
            if (!TodoItems.Contains(item)) return;
            DetachItemEvents(item);
            TodoItems.Remove(item);
            RefreshFilter();
            UpdateStatusText();
            Logger.Info("MainViewModel", $"Item deleted: id={item.Id[..8]}");
        }

        [RelayCommand]
        private void Pin()
        {
            IsPinned = !IsPinned;
            Logger.Info("MainViewModel", $"Pin toggled: {IsPinned}");
        }

        [RelayCommand]
        private void TogglePin()
        {
            IsPinned = !IsPinned;
        }

        [RelayCommand]
        private void ChangeTheme(ThemeDefinition theme)
        {
            if (theme == null) return;
            CurrentThemeName = theme.Name;
            ThemeManager.Apply(theme);
            Logger.Info("MainViewModel", $"Theme changed to: {theme.Name}");
        }

        [RelayCommand]
        private void SetFilter(string filter)
        {
            IsAllChecked = filter == "all";
            IsActiveChecked = filter == "active";
            IsDoneChecked = filter == "done";
        }

        public void RefreshFilter()
        {
            _collectionView?.Refresh();
            UpdateStatusText();
        }

        public void AttachItemEvents(TodoItem item)
        {
            item.PropertyChanged += Item_PropertyChanged;
        }

        public void DetachItemEvents(TodoItem item)
        {
            item.PropertyChanged -= Item_PropertyChanged;
        }

        private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TodoItem.IsCompleted) ||
                e.PropertyName == nameof(TodoItem.IsExpanded) ||
                e.PropertyName == nameof(TodoItem.SubTaskSummary) ||
                e.PropertyName == nameof(TodoItem.SubTaskProgress))
            {
                Application.Current.Dispatcher.Invoke(() => { RefreshFilter(); });
            }
        }

        public void UpdateStatusText()
        {
            var total = TodoItems.Count;
            var completed = TodoItems.Count(i => i.IsCompleted);
            var pending = total - completed;

            var visibleCount = _collectionView?.Cast<object>().Count() ?? total;

            ShowEmptyHint = visibleCount == 0;

            StatusText = visibleCount == total
                ? $"已完成 {completed}/{total}  ·  剩余 {pending} 项"
                : $"已筛选 {visibleCount}/{total} 项";
        }

        public void InsertItem(TodoItem item, int index = 0)
        {
            AttachItemEvents(item);
            if (index >= 0 && index <= TodoItems.Count)
                TodoItems.Insert(index, item);
            else
                TodoItems.Add(item);
            RefreshFilter();
        }

        public void MoveItem(int oldIndex, int newIndex)
        {
            if (oldIndex < 0 || oldIndex >= TodoItems.Count) return;
            if (newIndex < 0 || newIndex >= TodoItems.Count) return;
            if (oldIndex == newIndex) return;

            TodoItems.Move(oldIndex, newIndex);
            _collectionView?.Refresh();
        }

        public void AddSubTask(TodoItem parent, SubTask subTask)
        {
            parent.SubTasks.Add(subTask);
            parent.RefreshStats();
            parent.IsExpanded = true;
            RefreshFilter();
        }

        public void RemoveSubTask(TodoItem parent, SubTask subTask)
        {
            if (parent.SubTasks.Contains(subTask))
            {
                parent.SubTasks.Remove(subTask);
                parent.RefreshStats();
                RefreshFilter();
            }
        }

        public void UpdateReminder(TodoItem item, DateTime? reminderTime, bool isRemoved)
        {
            if (isRemoved)
            {
                item.ReminderTime = null;
                item.IsReminded = false;
            }
            else if (reminderTime.HasValue)
            {
                item.ReminderTime = reminderTime.Value;
                item.IsReminded = false;
            }
        }

        public void OnReminderFired(TodoItem item)
        {
            _onReminderFired?.Invoke(item);
        }
    }
}