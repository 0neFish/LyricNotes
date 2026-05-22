using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;
using 歌词便签;

namespace 歌词便签.Services
{
    public class TrayService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly Window _window;
        private bool _isExiting;

        public TrayService(Window window)
        {
            _window = window;
            Logger.Debug("TrayService", "Creating NotifyIcon...");

            _notifyIcon = new NotifyIcon
            {
                Icon = CreateAppIcon(),
                Text = "桌面便签",
                Visible = true
            };

            _notifyIcon.DoubleClick += (_, _) => ShowWindow();

            var menu = new ContextMenuStrip();
            menu.Items.Add("显示", null, (_, _) => ShowWindow());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (_, _) => ExitApp());
            _notifyIcon.ContextMenuStrip = menu;

            Logger.Info("TrayService", "NotifyIcon created and visible");
        }

        public bool IsExiting => _isExiting;

        public void HideWindow()
        {
            _window.Hide();
            Logger.Debug("TrayService", "Window hidden to tray");
        }

        public void ShowNotification(string title, string text)
        {
            _notifyIcon.ShowBalloonTip(5000, title, text, ToolTipIcon.Info);
            Logger.Debug("TrayService", $"Balloon shown: \"{title}\" — \"{text}\"");
        }

        private void ShowWindow()
        {
            _window.Show();
            if (_window.WindowState == WindowState.Minimized)
            {
                _window.WindowState = WindowState.Normal;
            }
            _window.Activate();
            Logger.Debug("TrayService", "Window restored from tray");
        }

        private void ExitApp()
        {
            Logger.Info("TrayService", "Exit requested from tray menu");
            _isExiting = true;
            _notifyIcon.Visible = false;
            _window.Close();
        }

        private static Icon CreateAppIcon()
        {
            Bitmap? bitmap = null;
            IntPtr handle = IntPtr.Zero;
            try
            {
                bitmap = new Bitmap(16, 16);
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Transparent);

                    using var bgBrush = new SolidBrush(Color.FromArgb(255, 181, 167));
                    using var textBrush = new SolidBrush(Color.White);

                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                    g.FillRoundedRectangle(bgBrush, 1, 1, 14, 14, 3);

                    using var fontFamily = new System.Drawing.FontFamily("Segoe UI");
                    using var font = new Font(fontFamily, 8, System.Drawing.FontStyle.Bold);
                    g.DrawString("T", font, textBrush, 4, 3);
                }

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
        }

        public void Dispose()
        {
            Logger.Info("TrayService", "Disposing resources");
            _notifyIcon?.ContextMenuStrip?.Dispose();
            _notifyIcon?.Icon?.Dispose();
            _notifyIcon?.Dispose();
        }
    }

    internal static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            using var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(x, y, r * 2, r * 2, 180, 90);
            path.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90);
            path.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90);
            path.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90);
            path.CloseFigure();
            g.FillPath(brush, path);
        }
    }
}
