using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using 歌词便签.Controls;
using 歌词便签.Models;
using 歌词便签.Services;

namespace 歌词便签.Views
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<TodoItem> _todoItems;
        private readonly DataService _dataService;
        private readonly ReminderService _reminderService;
        private readonly TrayService _trayService;
        private ICollectionView? _collectionView;
        private bool _isLoaded;
        private bool _isPinned;
        private string _currentThemeName = "🌸 樱花粉";

        // 拖拽状态
        private Point _dragStartPoint;
        private TodoItem? _dragItem;

        public MainWindow()
        {
            Logger.Info("MainWindow", "Initializing...");
            InitializeComponent();
            _todoItems = new ObservableCollection<TodoItem>();
            _dataService = new DataService();
            _reminderService = new ReminderService(_todoItems, OnReminderFired);
            _trayService = new TrayService(this);
            TodoListBox.ItemsSource = _todoItems;
            _collectionView = CollectionViewSource.GetDefaultView(_todoItems);
            TodoListBox.ItemsSource = _collectionView;
            Logger.Info("MainWindow", "Constructor complete");
        }

        // ===================== 初始化 =====================

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Logger.Info("MainWindow", "Window_Loaded started");

            App.SaveMainWindowHandle(this);

            var data = await _dataService.LoadAsync();

            if (data.Items != null)
            {
                foreach (var item in data.Items)
                {
                    AttachItemEvents(item);
                    _todoItems.Add(item);
                }
            }

            Topmost = data.IsPinned;
            _isPinned = data.IsPinned;
            UpdatePinUI();

            RestoreWindowPosition(data);

            _currentThemeName = data.ThemeName;
            var theme = ThemeDefinition.Get(_currentThemeName);
            if (theme != null)
            {
                try
                {
                    ThemeManager.Apply(theme);
                    Logger.Info("MainWindow", $"Theme applied: {theme.Name}");
                }
                catch (Exception ex)
                {
                    Logger.Error("MainWindow", $"Failed to apply theme '{theme.Name}'", ex);
                }
            }
            else
            {
                Logger.Warning("MainWindow", $"Theme '{_currentThemeName}' not found in presets");
            }

            UpdateUI();
            _isLoaded = true;
            Logger.Info("MainWindow", $"Window_Loaded complete — {_todoItems.Count} items loaded, pinned={_isPinned}, theme={_currentThemeName}");
        }

        private async void Window_Closing(object sender, CancelEventArgs e)
        {
            if (!_trayService.IsExiting)
            {
                Logger.Debug("MainWindow", "Close clicked — hiding to tray");
                e.Cancel = true;
                _trayService.HideWindow();
                return;
            }

            Logger.Info("MainWindow", "Window closing — exiting app");
            _reminderService.Dispose();
            _trayService.Dispose();
            await SaveAsync();
        }

        // ===================== 添加任务 =====================

        private void AddButton_Click(object sender, RoutedEventArgs e) => AddTodoItem();

        private void InputTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(InputTextBox.Text))
            {
                AddTodoItem();
                e.Handled = true;
            }
        }

        private void InputTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            AddButton.IsEnabled = !string.IsNullOrWhiteSpace(InputTextBox.Text);
            PlaceholderText.Visibility = string.IsNullOrEmpty(InputTextBox.Text)
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddTodoItem()
        {
            var content = InputTextBox.Text.Trim();
            if (string.IsNullOrEmpty(content)) return;

            var item = new TodoItem { Content = content };
            AttachItemEvents(item);
            _todoItems.Insert(0, item);

            InputTextBox.Clear();
            InputTextBox.Focus();
            UpdateUI();
            AutoSave();
            Logger.Info("MainWindow", $"Item added: id={item.Id[..8]} content=\"{item.Content}\"");
        }

        // ===================== 删除任务 =====================

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is TodoItem item)
                DeleteItem(item);
        }

        private void DeleteItem(TodoItem item)
        {
            if (!_todoItems.Contains(item)) return;

            var dlg = new ConfirmDialog("删除确认", $"确定要删除「{item.Content}」吗？",
                "删除", "取消", ConfirmType.Danger, "🗑️")
            {
                Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            if (dlg.ShowDialog() != true || !dlg.IsConfirmed) return;

            DetachItemEvents(item);
            _todoItems.Remove(item);
            UpdateUI();
            AutoSave();
            Logger.Info("MainWindow", $"Item deleted: id={item.Id[..8]} content=\"{item.Content}\"");
        }

        // ===================== 右键菜单 =====================

        private void EditMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.DataContext is TodoItem item)
            {
                var oldContent = item.Content;
                var dialog = new InputDialog("编辑待办事项", "内容", item.Content)
                {
                    Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
                {
                    item.Content = dialog.Result.Trim();
                    AutoSave();
                    Logger.Info("MainWindow", $"Item edited: id={item.Id[..8]} \"{oldContent}\" → \"{item.Content}\"");
                }
            }
        }

        private void ReminderMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.DataContext is TodoItem item)
                OpenReminderDialog(item);
        }

        private void DeleteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.DataContext is TodoItem item)
                DeleteItem(item);
        }

        // ===================== 提醒功能 =====================

        private void ReminderButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is TodoItem item)
                OpenReminderDialog(item);
        }

        private void OpenReminderDialog(TodoItem item)
        {
            var oldTime = item.ReminderTime;
            var dialog = new ReminderWindow(item.ReminderTime)
            {
                Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            if (dialog.ShowDialog() == true)
            {
                if (dialog.IsRemoved)
                {
                    item.ReminderTime = null;
                    item.IsReminded = false;
                    Logger.Info("MainWindow", $"Reminder removed for item id={item.Id[..8]}");
                }
                else if (dialog.SelectedDateTime.HasValue)
                {
                    item.ReminderTime = dialog.SelectedDateTime.Value;
                    item.IsReminded = false;
                    Logger.Info("MainWindow", $"Reminder set for item id={item.Id[..8]} at {dialog.SelectedDateTime.Value:yyyy-MM-dd HH:mm}");
                }
                AutoSave();
            }
        }

        private void OnReminderFired(TodoItem item)
        {
            Logger.Info("MainWindow", $"Reminder fired: id={item.Id[..8]} content=\"{item.Content}\"");
            ShowWindow();
            _trayService.ShowNotification("⏰ 提醒", item.Content);
            var dlg = new ConfirmDialog("⏰ 提醒", item.Content, "知道了", "", ConfirmType.Info, "⏰")
            {
                Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            dlg.ShowDialog();
            AutoSave();
        }

        // ===================== 子任务 =====================

        private void ToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is TodoItem item)
            {
                item.IsExpanded = !item.IsExpanded;
            }
        }

        private void AddSubTaskMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.DataContext is TodoItem parent)
            {
                var dialog = new InputDialog("添加子任务", "子任务内容", "")
                {
                    Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner
                };
                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
                {
                    var sub = new SubTask { Content = dialog.Result.Trim() };
                    parent.SubTasks.Add(sub);
                    parent.RefreshStats();
                    parent.IsExpanded = true;
                    UpdateUI();
                    AutoSave();
                    Logger.Info("MainWindow", $"SubTask added to item id={parent.Id[..8]}: \"{sub.Content}\"");
                }
            }
        }

        private void DeleteSubTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is SubTask sub)
            {
                var parent = _todoItems.FirstOrDefault(p => p.SubTasks.Contains(sub));
                if (parent != null && parent.SubTasks.Contains(sub))
                {
                    parent.SubTasks.Remove(sub);
                    parent.RefreshStats();
                    UpdateUI();
                    AutoSave();
                    Logger.Info("MainWindow", $"SubTask deleted from item id={parent.Id[..8]}");
                }
            }
        }

        // ===================== 监听项目变化 =====================

        private void AttachItemEvents(TodoItem item) => item.PropertyChanged += Item_PropertyChanged;
        private void DetachItemEvents(TodoItem item) => item.PropertyChanged -= Item_PropertyChanged;

        private void Item_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TodoItem.IsCompleted) ||
                e.PropertyName == nameof(TodoItem.IsExpanded) ||
                e.PropertyName == nameof(TodoItem.SubTaskSummary) ||
                e.PropertyName == nameof(TodoItem.SubTaskProgress))
            {
                Dispatcher.Invoke(() => { UpdateUI(); AutoSave(); });
            }
        }

        // ===================== 置顶功能 =====================

        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            _isPinned = !_isPinned;
            Topmost = _isPinned;
            UpdatePinUI();
            AutoSave();
        }

        private void UpdatePinUI()
        {
            PinIcon.Opacity = _isPinned ? 1.0 : 0.5;
            PinButton.ToolTip = _isPinned ? "取消置顶" : "置顶";
        }

        // ===================== 主题切换 =====================

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            ThemeListPanel.Children.Clear();

            foreach (var theme in ThemeDefinition.Presets)
            {
                var btn = new Button
                {
                    Content = theme.Name,
                    FontSize = 13,
                    Padding = new Thickness(10, 6, 10, 6),
                    Margin = new Thickness(0, 1, 0, 1),
                    Cursor = Cursors.Hand,
                    Tag = theme,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                };

                if (theme.Name == _currentThemeName)
                {
                    btn.Content = "✓ " + theme.Name;
                    btn.FontWeight = FontWeights.SemiBold;
                }

                btn.Click += (_, _) =>
                {
                    _currentThemeName = theme.Name;
                    ThemeManager.Apply(theme);
                    ThemePopup.IsOpen = false;
                    AutoSave();
                    Logger.Info("MainWindow", $"Theme changed to: {theme.Name}");
                };

                btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.PrimaryLight));

                ThemeListPanel.Children.Add(btn);
            }

            ThemePopup.IsOpen = true;
        }

        // ===================== 搜索 / 筛选 =====================

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            RefreshFilter();
        }

        private void FilterButton_Checked(object sender, RoutedEventArgs e)
        {
            if (FilterAll == null || FilterActive == null || FilterDone == null)
                return;

            if (sender == FilterAll && FilterAll.IsChecked == true)
            {
                FilterActive.IsChecked = false;
                FilterDone.IsChecked = false;
            }
            else if (sender == FilterActive && FilterActive.IsChecked == true)
            {
                FilterAll.IsChecked = false;
                FilterDone.IsChecked = false;
            }
            else if (sender == FilterDone && FilterDone.IsChecked == true)
            {
                FilterAll.IsChecked = false;
                FilterActive.IsChecked = false;
            }
            RefreshFilter();
        }

        private void RefreshFilter()
        {
            if (_collectionView == null) return;

            var searchText = SearchBox?.Text?.Trim().ToLower() ?? "";
            var isAll = FilterAll?.IsChecked == true;
            var isActive = FilterActive?.IsChecked == true;
            var isDone = FilterDone?.IsChecked == true;

            _collectionView.Filter = item =>
            {
                if (item is not TodoItem todo) return false;

                if (!string.IsNullOrEmpty(searchText) &&
                    !todo.Content.ToLower().Contains(searchText))
                    return false;

                if (isActive && todo.IsCompleted) return false;
                if (isDone && !todo.IsCompleted) return false;

                return true;
            };

            _collectionView.Refresh();
            UpdateUI();
        }

        // ===================== 拖拽排序 =====================

        private void TodoListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(TodoListBox);
            _dragItem = null;
        }

        private void TodoListBox_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;

            var pos = e.GetPosition(TodoListBox);
            if (Math.Abs(pos.X - _dragStartPoint.X) < 5 &&
                Math.Abs(pos.Y - _dragStartPoint.Y) < 5) return;

            var item = FindListBoxItem(e.OriginalSource as DependencyObject);
            if (item == null) return;

            _dragItem = item.DataContext as TodoItem;
            if (_dragItem == null) return;

            DragDrop.DoDragDrop(TodoListBox, _dragItem, DragDropEffects.Move);
        }

        private void TodoListBox_DragOver(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(typeof(TodoItem))) return;
            e.Effects = DragDropEffects.Move;
            e.Handled = true;

            UpdateInsertionLine(e.GetPosition(TodoListBox));
        }

        private void TodoListBox_DragLeave(object sender, DragEventArgs e)
        {
            InsertionLine.Visibility = Visibility.Collapsed;
        }

        private void TodoListBox_Drop(object sender, DragEventArgs e)
        {
            InsertionLine.Visibility = Visibility.Collapsed;

            if (!e.Data.GetDataPresent(typeof(TodoItem))) return;
            if (e.Data.GetData(typeof(TodoItem)) is not TodoItem draggedItem) return;
            if (draggedItem != _dragItem) return;

            var dropPos = e.GetPosition(TodoListBox);
            var targetIndex = GetDropIndex(dropPos);

            var oldIndex = _todoItems.IndexOf(draggedItem);
            if (oldIndex < 0 || oldIndex == targetIndex) return;

            _todoItems.Move(oldIndex, targetIndex);
            _collectionView?.Refresh();
            AutoSave();
            Logger.Debug("MainWindow", $"Item reordered: id={draggedItem.Id[..8]} moved from index {oldIndex} to {targetIndex}");
        }

        private void UpdateInsertionLine(Point dropPos)
        {
            var index = GetDropIndex(dropPos);
            if (index < 0) { InsertionLine.Visibility = Visibility.Collapsed; return; }

            var item = TodoListBox.ItemContainerGenerator.ContainerFromIndex(
                Math.Min(index, _todoItems.Count - 1)) as FrameworkElement;

            if (item != null)
            {
                var top = item.TransformToAncestor(TodoListBox).Transform(new Point()).Y;
                if (index >= _todoItems.Count)
                    top += item.ActualHeight;

                InsertionLine.Margin = new Thickness(12, top - 1.5, 12, 0);
                InsertionLine.Visibility = Visibility.Visible;
            }
        }

        private int GetDropIndex(Point dropPos)
        {
            for (int i = 0; i < _todoItems.Count; i++)
            {
                var item = TodoListBox.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
                if (item == null) continue;

                var bounds = item.TransformToAncestor(TodoListBox).TransformBounds(
                    new Rect(0, 0, item.ActualWidth, item.ActualHeight));

                if (dropPos.Y < bounds.Top + bounds.Height / 2)
                    return i;
            }
            return _todoItems.Count;
        }

        private static ListBoxItem? FindListBoxItem(DependencyObject? dep)
        {
            while (dep != null && dep is not ListBoxItem)
                dep = VisualTreeHelper.GetParent(dep);
            return dep as ListBoxItem;
        }

        // ===================== 窗口控制 =====================

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) return;
            DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => _trayService.HideWindow();
        private void CloseButton_Click(object sender, RoutedEventArgs e) => _trayService.HideWindow();

        private void ShowWindow()
        {
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        // ===================== 界面更新 =====================

        private void UpdateUI()
        {
            var total = _todoItems.Count;
            var completed = _todoItems.Count(i => i.IsCompleted);
            var pending = total - completed;

            var visibleCount = _collectionView?.Cast<object>().Count() ?? total;

            EmptyHint.Visibility = visibleCount == 0 ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = visibleCount == total
                ? $"已完成 {completed}/{total}  ·  剩余 {pending} 项"
                : $"已筛选 {visibleCount}/{total} 项";
        }

        // ===================== 保存 =====================

        private CancellationTokenSource? _autoSaveCts;
        private const int AutoSaveDelayMs = 500;

        private void AutoSave()
        {
            if (!_isLoaded) return;

            _autoSaveCts?.Cancel();
            _autoSaveCts = new CancellationTokenSource();
            var token = _autoSaveCts.Token;

            Task.Delay(AutoSaveDelayMs, token).ContinueWith(async _ =>
            {
                if (!token.IsCancellationRequested)
                    await SaveAsync();
            }, TaskScheduler.Default);
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            try
            {
                var data = new AppData
                {
                    IsPinned = _isPinned,
                    WindowLeft = Left,
                    WindowTop = Top,
                    WindowWidth = Width,
                    WindowHeight = Height,
                    ThemeName = _currentThemeName,
                    Items = _todoItems.ToList()
                };
                await _dataService.SaveAsync(data);
            }
            catch (Exception ex)
            {
                Logger.Error("MainWindow", "AutoSave failed", ex);
            }
        }

        private void RestoreWindowPosition(AppData data)
        {
            if (data.WindowLeft >= 0 && data.WindowTop >= 0)
            {
                var sw = SystemParameters.WorkArea.Width;
                var sh = SystemParameters.WorkArea.Height;
                var left = data.WindowLeft;
                var top = data.WindowTop;
                var w = Math.Max(MinWidth, Math.Min(data.WindowWidth, sw));
                var h = Math.Max(MinHeight, Math.Min(data.WindowHeight, sh));
                if (left + w > sw) left = sw - w - 20;
                if (top + h > sh) top = sh - h - 20;
                if (left < 0) left = 20;
                if (top < 0) top = 20;
                Left = left; Top = top; Width = w; Height = h;
            }
        }

        // ===================== 鼠标滚轮优化 =====================

        private void TodoListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var sv = FindScrollViewer(TodoListBox);
            if (sv != null)
            {
                sv.ScrollToVerticalOffset(sv.VerticalOffset - e.Delta / 3);
                e.Handled = true;
            }
        }

        private static ScrollViewer? FindScrollViewer(DependencyObject dep)
        {
            if (dep is ScrollViewer sv) return sv;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dep); i++)
            {
                var child = VisualTreeHelper.GetChild(dep, i);
                var result = FindScrollViewer(child);
                if (result != null) return result;
            }
            return null;
        }
    }
}
