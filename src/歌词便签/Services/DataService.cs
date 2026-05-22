using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using 歌词便签.Models;

namespace 歌词便签.Services
{
    public class DataService
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _writeLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        public DataService()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var dir = Path.Combine(appData, "桌面便签");
            Directory.CreateDirectory(dir);
            _filePath = Path.Combine(dir, "data.json");
            Logger.Info("DataService", $"Data path: {_filePath}");
        }

        public async Task<AppData> LoadAsync()
        {
            if (!File.Exists(_filePath))
            {
                Logger.Info("DataService", "No data file found, returning defaults");
                return new AppData();
            }

            try
            {
                var json = await File.ReadAllTextAsync(_filePath, Encoding.UTF8);
                var data = JsonSerializer.Deserialize<AppData>(json, JsonOptions) ?? new AppData();
                Logger.Info("DataService", $"Loaded {data.Items?.Count ?? 0} items from {_filePath}");
                return data;
            }
            catch (Exception ex)
            {
                Logger.Error("DataService", $"Failed to load data from {_filePath}", ex);
                return new AppData();
            }
        }

        public async Task SaveAsync(AppData data)
        {
            await _writeLock.WaitAsync();
            try
            {
                var json = JsonSerializer.Serialize(data, JsonOptions);
                var tempPath = _filePath + ".tmp";
                await File.WriteAllTextAsync(tempPath, json, Encoding.UTF8);
                if (File.Exists(_filePath))
                    File.Delete(_filePath);
                File.Move(tempPath, _filePath);
                Logger.Debug("DataService", $"Saved {data.Items?.Count ?? 0} items");
            }
            catch (Exception ex)
            {
                Logger.Error("DataService", $"Failed to save data to {_filePath}", ex);
            }
            finally
            {
                _writeLock.Release();
            }
        }
    }
}
