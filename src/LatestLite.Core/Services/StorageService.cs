using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LatestLite.Core.Models;

namespace LatestLite.Core.Services
{
    public class StorageService
    {
        private readonly string _appDataFolder;
        private readonly string _appsFilePath;
        private readonly string _settingsFilePath;

        public StorageService()
        {
            // %LocalAppData%\LatestLite に設定ファイルを配置
            _appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LatestLite"
            );
            
            Directory.CreateDirectory(_appDataFolder);
            
            _appsFilePath = Path.Combine(_appDataFolder, "apps.json");
            _settingsFilePath = Path.Combine(_appDataFolder, "settings.json");
        }

        /// <summary>
        /// 監視対象アプリ一覧を読み込みます。
        /// </summary>
        public async Task<List<MonitoredApp>> LoadAppsAsync()
        {
            if (!File.Exists(_appsFilePath))
                return new List<MonitoredApp>();

            try
            {
                string json = await File.ReadAllTextAsync(_appsFilePath);
                return JsonSerializer.Deserialize<List<MonitoredApp>>(json) ?? new List<MonitoredApp>();
            }
            catch
            {
                // 読み込み失敗時は空リストを返す
                return new List<MonitoredApp>();
            }
        }

        /// <summary>
        /// 監視対象アプリ一覧を保存します。
        /// </summary>
        public async Task SaveAppsAsync(List<MonitoredApp> apps)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(apps, options);
            await File.WriteAllTextAsync(_appsFilePath, json);
        }

        /// <summary>
        /// アプリ設定を読み込みます。
        /// </summary>
        public async Task<AppSettings> LoadSettingsAsync()
        {
            if (!File.Exists(_settingsFilePath))
                return new AppSettings();

            try
            {
                string json = await File.ReadAllTextAsync(_settingsFilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        /// <summary>
        /// アプリ設定を保存します。
        /// </summary>
        public async Task SaveSettingsAsync(AppSettings settings)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(settings, options);
            await File.WriteAllTextAsync(_settingsFilePath, json);
        }
    }
}
