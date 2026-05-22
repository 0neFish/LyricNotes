# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

歌词便签 (Desktop Sticky Notes) — a WPF/.NET 7.0 Windows desktop application for managing todo items with reminders, sub-tasks, drag-and-drop reordering, and theme support.

## Build Commands

```powershell
dotnet build                    # Debug build
dotnet build -c Release        # Release build
dotnet run --project src/歌词便签  # Run directly
```

Output .exe lands at `src\歌词便签\bin\Debug\net7.0-windows\歌词便签.exe` (or Release). A post-build step copies build artifacts to the solution root.

## Architecture

**Single-project WPF** with MVVM-like separation:

- `Views/` — Window code-behind (MainWindow, InputDialog, ReminderWindow, ConfirmDialog)
- `Models/` — TodoItem, SubTask, AppData, ThemeDefinition
- `Services/` — DataService (JSON persistence), ReminderService (on-demand timer), TrayService, ThemeManager, Logger
- `Controls/` — ConfirmDialog (reusable confirmation dialog)
- `Helpers/` — BoolToVisConverter
- `ViewModels/` — MainViewModel (MVVM support)

**Key architectural patterns:**
- Singleton enforcement via `Global\歌词便签_Singleton_Mutex` — if another instance is running, the existing window is activated and the new process exits
- Window handle saved to `%APPDATA%\歌词便签\window_handle.txt` for cross-instance activation via Win32 `IsWindow`/`ShowWindow`/`SetForegroundWindow`
- Data persisted to `%APPDATA%\歌词便签\data.json` using `System.Text.Json`
- Theme system applies colors/brushes to `Application.Current.Resources` at runtime
- Drag-and-drop reordering with visual insertion line, `CollectionView` filtering for search/status
- AutoSave debouncing (500ms) to coalesce rapid changes

**Data model:**
- `AppData` holds window state, pinned flag, theme name, and list of `TodoItem`
- `TodoItem` has `ObservableCollection<SubTask>`, reminder time, completion state, expand state
- PropertyChanged events propagate to UI; `RefreshStats()` updates computed properties (SubTaskSummary, SubTaskProgress)

## File Layout

```
src/歌词便签/
  App.xaml(.cs)          # App startup, singleton mutex, global exception handlers
  歌词便签.csproj
  Controls/ConfirmDialog.xaml(.cs)
  Helpers/BoolToVisConverter.cs
  Models/
    AppData.cs
    SubTask.cs
    ThemeDefinition.cs
    TodoItem.cs
  Services/
    DataService.cs       # JSON load/save to %APPDATA%, atomic write with SemaphoreSlim
    Logger.cs
    ReminderService.cs   # On-demand timer (schedules next reminder, stops when none pending)
    ThemeManager.cs       # Cached PropertyInfo for reflection optimization
    TrayService.cs       # System tray icon with proper GDI resource management
  ViewModels/
    MainViewModel.cs     # MVVM ViewModel (CommunityToolkit.Mvvm)
  Views/
    InputDialog.xaml(.cs)
    MainWindow.xaml(.cs)
    ReminderWindow.xaml(.cs)
```

## Recent Fixes (2026-05-23)

- **TrayService.CreateAppIcon**: Fixed GDI resource leak — handle must remain valid until after Icon.Clone()
- **ReminderService.ScheduleNext**: Fixed nullable timer access with explicit null check
- **DataService**: Atomic write with SemaphoreSlim(1,1) to prevent concurrent write corruption
- **AutoSave**: Debounced with CancellationTokenSource (500ms delay) to coalesce rapid saves