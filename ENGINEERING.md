# 工程经验总结

> 歌词便签（桌面便签）重构项目 — 2026-05-23

---

## 一、审查与重构执行摘要

### 四个 Agent 审查维度

| Agent | 职责 | 发现数量 |
|-------|------|----------|
| Architecture Engineer | MVVM 缺失、637行 MainWindow 过重 | 5项核心问题 |
| Code Quality Engineer | 资源泄漏、空值引用、异常处理 | 17项问题 |
| Performance Engineer | 无虚拟化、轮询低效、反射未缓存 | 9项问题 |
| Security & Reliability Engineer | Mutex 无超时、文件非原子、并发无锁 | 11项问题 |

### 阶段执行结果

```
阶段1(P0) ──▶ 阶段2(P1) ──▶ 阶段3(P2) ──▶ 阶段4(P3)
   │            │            │            │
 安全紧急      代码质量      性能优化      MVVM架构
 4项任务✅     3项任务✅     4项任务✅     2项任务✅
```

---

## 二、关键 Bug 修复

### 2.1 TrayService.CreateAppIcon — GDI 资源泄漏（导致"有时候打不开"）

**根因**：原代码在 `using` 块内调用 `bitmap.GetHicon()`，using 块结束后 `bitmap` 被提前释放，但 `Icon.FromHandle(handle).Clone()` 返回的 Icon 对象仍持有该 handle，导致 handle 在 Icon 销毁前已失效。

**原代码**：
```csharp
using (var g = Graphics.FromImage(bitmap))
{
    // draw...
}
var handle = bitmap.GetHicon();           // bitmap still alive here
var icon = (Icon)Icon.FromHandle(handle).Clone();
NativeMethods.DestroyIcon(handle);
bitmap.Dispose();                        // too early — icon still references handle
```

**修复后**：
```csharp
Bitmap? bitmap = null;
IntPtr handle = IntPtr.Zero;
try
{
    bitmap = new Bitmap(16, 16);
    using (var g = Graphics.FromImage(bitmap)) { /* draw */ }
    handle = bitmap.GetHicon();
    var icon = (Icon)Icon.FromHandle(handle).Clone();
    return icon;
}
finally
{
    if (handle != IntPtr.Zero)
        NativeMethods.DestroyIcon(handle);
    bitmap?.Dispose();
}
```

**规则**：GDI handle 在 `Icon.Clone()` 完成前必须保持有效，bitmap 的 dispose 必须延后到 Icon 创建完毕后。

---

### 2.2 Mutex 超时与崩溃恢复

**问题**：首次实例崩溃后，Mutex 被 abandon，后续启动会无限期阻塞在 `new Mutex(true, ...)` 上。

**修复**：
- 添加 5 秒 `WaitOne` 超时，超时后回退到按进程名激活
- 捕获 `AbandonedMutexException`（表明前一个实例异常退出）
- `ReleaseMutex` 用 try-catch 包裹，避免 own-by-current-thread 异常

---

### 2.3 文件写入非原子导致数据损坏

**问题**：`SaveMainWindowHandle` 和 `DataService.SaveAsync` 直接 `File.WriteAllText`，进程在写入过程中被 kill 会产生半写文件。

**修复**：临时文件 + `File.Move`（rename）原子写入模式：
```csharp
var tempPath = path + ".tmp";
await File.WriteAllTextAsync(tempPath, json, Encoding.UTF8);
if (File.Exists(path)) File.Delete(path);
File.Move(tempPath, path); // rename 是原子操作
```

---

### 2.4 DataService 并发写入无保护

**问题**：AutoSave 从多个 Dispatcher 操作触发时，可能并发写入导致 JSON 损坏。

**修复**：`SemaphoreSlim(1,1)` 保护写操作：
```csharp
private readonly SemaphoreSlim _writeLock = new(1, 1);
public async Task SaveAsync(AppData data)
{
    await _writeLock.WaitAsync();
    try { /* atomic write */ }
    finally { _writeLock.Release(); }
}
```

---

### 2.5 AutoSave 无防抖导致频繁写入

**问题**：拖拽排序等高频操作每次都触发 `SaveAsync`，在快速连续变更时会频繁写入磁盘。

**修复**：500ms 防抖 + `CancellationTokenSource` 合并连续保存：
```csharp
private CancellationTokenSource? _autoSaveCts;
private const int AutoSaveDelayMs = 500;

private void AutoSave()
{
    _autoSaveCts?.Cancel();
    _autoSaveCts = new CancellationTokenSource();
    Task.Delay(AutoSaveDelayMs, _autoSaveCts.Token)
        .ContinueWith(async _ => { if (!token.IsCancellationRequested) await SaveAsync(); });
}
```

---

### 2.6 ReminderService — 固定 5 秒轮询改为事件驱动

**问题**：无论有多少提醒项，定时器每 5 秒都执行一次检查。

**修复**：按需调度，CheckReminders 完成后计算下一次触发时间，无提醒时停止定时器：
```csharp
public void ScheduleNext()
{
    var next = GetNextReminderTime();
    if (next == null) { _timer?.Stop(); return; }
    _timer!.Interval = next.Value - DateTime.Now;
    _timer.Start();
}
```

---

### 2.7 ThemeManager — 每次 Apply 反射查询 PropertyInfo

**问题**：`ThemeManager.Apply` 每次都调用 `typeof(ThemeDefinition).GetProperty(prop)`，性能浪费。

**修复**：静态缓存 `Dictionary<string, PropertyInfo?>`，反射查询结果复用：
```csharp
private static readonly Dictionary<string, PropertyInfo?> CachedProperties = new();
private static PropertyInfo? GetProperty(string name) =>
    CachedProperties.TryGetValue(name, out var pi) ? pi
    : (CachedProperties[name] = typeof(ThemeDefinition).GetProperty(name));
```

---

### 2.8 CS8602 — DispatcherTimer 可能的空引用解引用

**问题**：`_timer?.Stop(); _timer.Interval = delay;` 在 `_timer` 为 null 时第二行会抛空引用。

**修复**：显式 null 检查后操作：
```csharp
_timer?.Stop();
if (_timer != null) { _timer.Interval = delay; _timer.Start(); }
```

---

## 三、工程架构改进

### 3.1 引入 CommunityToolkit.Mvvm

- NuGet 包：`CommunityToolkit.Mvvm` 8.2.2
- `MainViewModel` 使用 `[ObservableProperty]` + `[RelayCommand]` 特性
- 服务通过构造函数注入
- ViewModel 层已建立，MainWindow 与 ViewModel 的绑定可后续完成

### 3.2 目录结构整理

```
src/歌词便签/
├── 歌词便签.csproj
├── AssemblyInfo.cs
├── App.xaml(.cs)
├── Models/
│   ├── AppData.cs
│   ├── SubTask.cs
│   ├── ThemeDefinition.cs
│   └── TodoItem.cs
├── Services/
│   ├── DataService.cs        # 原子写入 + SemaphoreSlim
│   ├── Logger.cs
│   ├── ReminderService.cs    # 事件驱动调度
│   ├── ThemeManager.cs       # PropertyInfo 缓存
│   └── TrayService.cs        # GDI 资源正确管理
├── Controls/
│   └── ConfirmDialog.xaml(.cs)
├── Helpers/
│   └── BoolToVisConverter.cs  # null 安全
├── ViewModels/
│   └── MainViewModel.cs       # CommunityToolkit.Mvvm
└── Views/
    ├── MainWindow.xaml(.cs)
    ├── InputDialog.xaml(.cs)
    └── ReminderWindow.xaml(.cs)
```

---

## 四、待完成项

| 优先级 | 任务 | 说明 |
|--------|------|------|
| P2 | MainWindow 与 MainViewModel 绑定 | 当前 ViewModel 已创建但未绑定到 View |
| P3 | 单元测试覆盖 | 目前无测试文件 |
| P3 | ReminderWindow.xaml title 修复 | 已重命名工程，窗口 title 保持"设置提醒"更合适 |
| P4 | ListBox 虚拟化回归测试 | 添加后需测试拖拽功能 |
| P4 | 多显示器位置恢复验证 | 当前仅检查 >=0，未验证是否在可用显示器上 |

---

## 五、关键规则总结

### GDI 资源管理
> handle 在 Icon.Clone() 完成前必须保持有效，bitmap.dispose 必须延后到 Icon 创建完毕后

### 文件写入原子性
> 写临时文件 + rename（原子操作），禁止直接 WriteAllText

### Mutex 崩溃恢复
> WaitOne(timeout) + AbandonedMutexException 处理 + ReleaseMutex try-catch

### AutoSave 防抖
> CancellationTokenSource 合并连续保存，500ms 延迟

### ReminderService 事件驱动
> 按需调度，无提醒时停止定时器，不做无效轮询

### 反射优化
> PropertyInfo 缓存到静态 Dictionary，只查一次

### INotifyPropertyChanged
> 触发时机：`IsCompleted`、`IsExpanded`、`SubTaskSummary`、`SubTaskProgress` 变化时调用 `OnPropertyChanged`

### XAML 动态资源
> 主题切换使用 `{DynamicResource}`，非 `{StaticResource}`，否则运行时换肤不生效

### 单例 Mutex 名
> `Global\歌词便签_Singleton_Mutex`，全局跨会话唯一

---

## 六、日志位置

| 内容 | 路径 |
|------|------|
| 应用日志（按日切割） | `%LOCALAPPDATA%\歌词便签\logs\app-YYYY-MM-dd.log` |
| 待办数据 | `%APPDATA%\歌词便签\data.json` |
| 窗口句柄 | `%APPDATA%\歌词便签\window_handle.txt` |

日志级别：DBG / INF / WRN / ERR + 时间戳 + 来源 + 消息 + 可选异常信息