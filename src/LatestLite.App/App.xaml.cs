using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using LatestLite.Core.Services;
using LatestLite.App.Services;

namespace LatestLite.App
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        private System.Threading.Timer? _checkTimer;
        private VersionCheckService? _checkService;
        private StorageService? _storageService;
        private ToastNotificationService? _toastService;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var executor = new ScriptExecutor();
            _checkService = new VersionCheckService(executor);
            _storageService = new StorageService();
            _toastService = new ToastNotificationService();

            // 定期チェック用のタイマーを非同期でスケジュール起動
            _ = InitializeTimerAsync();
        }

        private async Task InitializeTimerAsync()
        {
            var settings = await _storageService!.LoadSettingsAsync();
            var interval = TimeSpan.FromMinutes(settings.CheckIntervalMinutes);

            // アプリ起動から5分後に初回のバックグラウンドチェックを行い、以降は設定間隔ごとに繰り返す
            _checkTimer = new System.Threading.Timer(
                async _ => await ExecuteBackgroundCheckAsync(),
                null,
                TimeSpan.FromMinutes(5),
                interval
            );
        }

        private async Task ExecuteBackgroundCheckAsync()
        {
            try
            {
                var settings = await _storageService!.LoadSettingsAsync();
                var apps = await _storageService.LoadAppsAsync();
                int outOfDateCount = 0;

                foreach (var app in apps)
                {
                    try
                    {
                        var latest = await _checkService!.CheckLatestVersionAsync(app);
                        app.LatestVersion = latest;
                        app.LastChecked = DateTime.Now;

                        if (!app.IsUpToDate)
                        {
                            outOfDateCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[BgCheck] Failed check for {app.Name}: {ex.Message}");
                    }
                }

                // 保存
                await _storageService.SaveAppsAsync(apps);

                // アラート通知表示
                if (settings.NotificationEnabled && outOfDateCount > 0)
                {
                    _toastService!.ShowUpdateAlert(outOfDateCount);
                }

                // メインウィンドウ表示中にデータをリアルタイム再同期するため、WPFのUIスレッドを呼び出す
                await Dispatcher.InvokeAsync(async () =>
                {
                    if (Current.MainWindow is MainWindow { DataContext: ViewModels.MainViewModel vm })
                    {
                        await vm.SyncFromStorageAsync();
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BgCheck] Process failed: {ex.Message}");
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _checkTimer?.Dispose();
            base.OnExit(e);
        }
    }
}
