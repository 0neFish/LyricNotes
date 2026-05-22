using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace 歌词便签.Services
{
    public static class Logger
    {
        private static readonly string _logDir;
        private static readonly SemaphoreSlim _lock = new(1, 1);
        private static string? _currentDate;
        private static string? _logPath;

        static Logger()
        {
            _logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "桌面便签", "logs");
            Directory.CreateDirectory(_logDir);
        }

        public static void Debug(string source, string message)
        {
            var line = Format("DBG", source, message, null);
            DebugWrite(line);
            _ = WriteAsync(line);
        }

        public static void Info(string source, string message)
        {
            var line = Format("INF", source, message, null);
            DebugWrite(line);
            _ = WriteAsync(line);
        }

        public static void Warning(string source, string message, Exception? ex = null)
        {
            var line = Format("WRN", source, message, ex);
            DebugWrite(line);
            _ = WriteAsync(line);
        }

        public static void Error(string source, string message, Exception? ex = null)
        {
            var line = Format("ERR", source, message, ex);
            if (ex != null)
                line += Environment.NewLine + ex.StackTrace;
            DebugWrite(line);
            _ = WriteAsync(line);
        }

        public static void Flush()
        {
            _lock.Wait(5000);
            _lock.Release();
        }

        private static string Format(string level, string source, string message, Exception? ex)
        {
            var ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var s = $"[{ts}] [{level}] [{source}] {message}";
            if (ex != null)
                s += $" | {ex.GetType().FullName}: {ex.Message}";
            return s;
        }

        [Conditional("DEBUG")]
        private static void DebugWrite(string line) => System.Diagnostics.Debug.WriteLine(line);

        private static string GetPath()
        {
            var date = DateTime.Now.ToString("yyyy-MM-dd");
            if (_currentDate != date)
            {
                _currentDate = date;
                _logPath = Path.Combine(_logDir, $"app-{date}.log");
            }
            return _logPath!;
        }

        private static async Task WriteAsync(string line)
        {
            await _lock.WaitAsync();
            try
            {
                var path = GetPath();
                await using var sw = new StreamWriter(path, append: true, encoding: System.Text.Encoding.UTF8);
                await sw.WriteLineAsync(line);
            }
            catch
            {
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}
