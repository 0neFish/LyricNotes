# LyricNotes (歌词便签)

一款简洁优雅的 Windows 桌面便签应用，支持待办管理、子任务、提醒、主题切换和系统托盘。

![.NET](https://img.shields.io/badge/.NET-7.0-blue)
![Platform](https://img.shields.io/badge/Platform-Windows%2010+-green)
![License](https://img.shields.io/badge/License-MIT-orange)

## 功能特性

- **待办事项管理** — 添加、完成、编辑、删除，拖拽排序
- **子任务** — 每个待办支持多层子任务，展开/收起查看进度
- **定时提醒** — 支持设定未来时间提醒，到时弹出通知
- **主题切换** — 5 种预设主题：樱花粉、薄荷绿、蓝莓紫、柠檬黄、蜜桃橙
- **系统托盘** — 关闭最小化到托盘，右键菜单退出
- **单例模式** — 多次启动自动激活已运行窗口
- **数据持久化** — JSON 本地存储于 `%APPDATA%\歌词便签\data.json`

## 系统要求

- Windows 10 及以上
- [.NET 7 Runtime](https://dotnet.microsoft.com/download/dotnet/7.0)

## 快速开始

### 运行应用

```powershell
.\歌词便签.exe
```

### 从源码构建

```powershell
dotnet build -c Release
```

构建产物位于 `src\歌词便签\bin\Release\net7.0-windows\歌词便签.exe`，自动复制到项目根目录。

## 项目结构

```
LyricNotes/
├── 歌词便签.sln
├── CLAUDE.md              # Claude Code 操作指南
├── ENGINEERING.md         # 工程重构经验总结
└── src/
    └── 歌词便签/
        ├── 歌词便签.csproj
        ├── App.xaml(.cs)       # 应用入口、单例Mutex、全局异常处理
        ├── Models/             # TodoItem, SubTask, AppData, ThemeDefinition
        ├── Services/           # DataService, Logger, ReminderService, ThemeManager, TrayService
        ├── Controls/           # ConfirmDialog
        ├── Helpers/           # BoolToVisConverter
        ├── ViewModels/        # MainViewModel (CommunityToolkit.Mvvm)
        └── Views/             # MainWindow, InputDialog, ReminderWindow
```

## 技术栈

| 分类 | 技术 |
|------|------|
| 框架 | WPF (.NET 7.0) |
| UI 样式 | 自定义无边框窗口 + 圆角设计 |
| MVVM | CommunityToolkit.Mvvm 8.2.2 |
| 系统托盘 | System.Windows.Forms.NotifyIcon |
| 数据存储 | System.Text.Json (JSON) |
| 架构 | 单项目 + Services 层分离 |

## 数据存储

| 内容 | 路径 |
|------|------|
| 待办数据 | `%APPDATA%\歌词便签\data.json` |
| 窗口句柄 | `%APPDATA%\歌词便签\window_handle.txt` |
| 应用日志 | `%LOCALAPPDATA%\歌词便签\logs\app-YYYY-MM-dd.log` |

## 开发说明

### 主要修复记录 (v0.2)

- **TrayService.CreateAppIcon** — 修复 GDI 资源泄漏导致"有时候打不开"
- **ReminderService** — 固定 5 秒轮询改为事件驱动调度，无提醒时停止定时器
- **DataService** — 添加 `SemaphoreSlim` 并发保护 + 临时文件原子写入
- **AutoSave** — 添加 500ms 防抖，合并快速连续变更的保存操作
- **ThemeManager** — `PropertyInfo` 反射结果缓存，避免重复查询
- **App.xaml.cs** — Mutex 添加 5 秒超时 + `AbandonedMutexException` 处理

详见 [ENGINEERING.md](./ENGINEERING.md)

## 版本历史

- **v0.2** (2026-05-23) — 重构版：Bug 修复、性能优化、引入 MVVM 架构
- **v0.1** (2026-05-22) — 初始版本：基础功能实现

## 开源协议

MIT License