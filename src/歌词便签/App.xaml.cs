using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using 歌词便签.Services;

namespace 歌词便签
{
    public partial class App : Application
    {
        private static Mutex? _mutex;
        private const string MutexName = @"Global\歌词便签_Singleton_Mutex";

        protected override void OnStartup(StartupEventArgs e)
        {
            Logger.Info("App", $"Application starting — process={Process.GetCurrentProcess().Id}");

            DispatcherUnhandledException += (_, args) =>
            {
                Logger.Error("App", "Dispatcher unhandled exception", args.Exception);
                args.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
                Logger.Error("App", "AppDomain unhandled exception", args.ExceptionObject as Exception);

            _mutex = new Mutex(true, MutexName, out var createdNew);

            if (!createdNew)
            {
                // 尝试获取 mutex，5秒超时
                try
                {
                    var acquired = _mutex.WaitOne(TimeSpan.FromSeconds(5));
                    if (!acquired)
                    {
                        Logger.Warning("App", "Mutex acquisition timed out — existing instance may be hung");
                        ActivateExistingInstance();
                        Environment.Exit(0);
                        return;
                    }
                }
                catch (AbandonedMutexException ex)
                {
                    Logger.Warning("App", "Abandoned mutex detected from previous crash", ex);
                    // 继续执行，因为 crash 的实例已不存在
                }

                // 成功获取锁，但实例已在运行，激活它然后退出
                Logger.Warning("App", "Another instance already running, activating existing window");
                _mutex.ReleaseMutex();
                ActivateExistingInstance();
                Environment.Exit(0);
                return;
            }

            Logger.Info("App", "Singleton mutex acquired — first instance");
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Logger.Info("App", "Application exiting");
            DeleteHandleFile();
            try { _mutex?.ReleaseMutex(); }
            catch (Exception ex) { Logger.Warning("App", "ReleaseMutex failed", ex); }
            _mutex?.Dispose();
            Logger.Flush();
            base.OnExit(e);
        }

        private static void ActivateExistingInstance()
        {
            var handlePath = GetHandleFilePath();
            if (File.Exists(handlePath))
            {
                try
                {
                    var text = File.ReadAllText(handlePath);
                    if (long.TryParse(text, out var hwndValue))
                    {
                        var hWnd = new IntPtr(hwndValue);
                        if (IsWindow(hWnd))
                        {
                            Logger.Info("App", $"Activating existing window handle=0x{hwndValue:X}");
                            ShowWindow(hWnd, SW_SHOWNORMAL);
                            SetForegroundWindow(hWnd);
                            return;
                        }
                        Logger.Warning("App", $"Stale handle file found — window 0x{hwndValue:X} no longer exists");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warning("App", "Failed to read handle file", ex);
                }
            }

            var current = Process.GetCurrentProcess();
            foreach (var proc in Process.GetProcessesByName(current.ProcessName))
            {
                if (proc.Id == current.Id) continue;
                try
                {
                    if (proc.HasExited) continue;
                    if (proc.MainWindowHandle != IntPtr.Zero)
                    {
                        Logger.Info("App", $"Activating by process PID={proc.Id}");
                        ShowWindow(proc.MainWindowHandle, SW_SHOWNORMAL);
                        SetForegroundWindow(proc.MainWindowHandle);
                        return;
                    }
                }
                catch
                {
                    Logger.Debug("App", $"Failed to access process {proc.Id}");
                }
            }

            Logger.Warning("App", "No existing window found to activate");
        }

        internal static void SaveMainWindowHandle(Window window)
        {
            try
            {
                var helper = new WindowInteropHelper(window);
                var handle = helper.Handle;
                var dir = GetHandleDirectory();
                Directory.CreateDirectory(dir);
                var filePath = GetHandleFilePath();
                var tempPath = filePath + ".tmp";
                var content = handle.ToInt64().ToString();

                // 原子写入：先写临时文件，再 rename
                File.WriteAllText(tempPath, content);
                if (File.Exists(filePath))
                    File.Delete(filePath);
                File.Move(tempPath, filePath);

                Logger.Debug("App", $"Saved window handle=0x{handle.ToInt64():X}");
            }
            catch (Exception ex)
            {
                Logger.Warning("App", "Failed to save window handle", ex);
            }
        }

        private static void DeleteHandleFile()
        {
            try
            {
                var path = GetHandleFilePath();
                if (File.Exists(path))
                {
                    File.Delete(path);
                    Logger.Debug("App", "Deleted handle file");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning("App", "Failed to delete handle file", ex);
            }
        }

        private static string GetHandleDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "桌面便签");
        }

        private static string GetHandleFilePath()
        {
            return Path.Combine(GetHandleDirectory(), "window_handle.txt");
        }

        private const int SW_SHOWNORMAL = 1;

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }
}
