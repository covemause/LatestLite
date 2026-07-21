using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LatestLite.Core.Models;
using LatestLite.Core.Services;
using LatestLite.App.Services;

namespace LatestLite.App.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly VersionCheckService _checkService;
        private readonly StorageService _storageService;
        private readonly ToastNotificationService _toastService;

        [ObservableProperty]
        private ObservableCollection<MonitoredApp> _apps = new();

        [ObservableProperty]
        private MonitoredApp? _selectedApp;

        [ObservableProperty]
        private string _newAppName = string.Empty;

        [ObservableProperty]
        private string _newCurrentVersion = "1.0.0";

        [ObservableProperty]
        private VersionCheckType _newCheckType = VersionCheckType.GitHub;

        [ObservableProperty]
        private string _newCheckParameter = string.Empty;

        [ObservableProperty]
        private string _newAdditionalParameter = string.Empty;

        // 設定のプロパティ
        [ObservableProperty]
        private string _language = "ja-JP";

        [ObservableProperty]
        private int _checkIntervalMinutes = 1440;

        [ObservableProperty]
        private bool _notificationEnabled = true;

        [ObservableProperty]
        private bool _runAtStartup = true;

        [ObservableProperty]
        private bool _isBusy;

        public MainViewModel()
        {
            var executor = new ScriptExecutor();
            _checkService = new VersionCheckService(executor);
            _storageService = new StorageService();
            _toastService = new ToastNotificationService();

            // コンストラクタから非同期でデータを初期ロード
            _ = SyncFromStorageAsync();
        }

        public async Task SyncFromStorageAsync()
        {
            IsBusy = true;
            try
            {
                var loadedApps = await _storageService.LoadAppsAsync();
                Apps = new ObservableCollection<MonitoredApp>(loadedApps);

                var settings = await _storageService.LoadSettingsAsync();
                Language = settings.Language;
                CheckIntervalMinutes = settings.CheckIntervalMinutes;
                NotificationEnabled = settings.NotificationEnabled;
                RunAtStartup = settings.RunAtStartup;

                // 言語初期設定適用
                LocalizationService.SetCulture(Language);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load initial data: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 登録されているすべてのアプリのバージョンを非同期で検証します。
        /// </summary>
        [RelayCommand]
        private async Task CheckAllAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            int outOfDateCount = 0;

            try
            {
                foreach (var app in Apps)
                {
                    try
                    {
                        string latest = await _checkService.CheckLatestVersionAsync(app);
                        app.LatestVersion = latest;
                        app.LastChecked = DateTime.Now;

                        if (!app.IsUpToDate)
                        {
                            outOfDateCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed checking {app.Name}: {ex.Message}");
                    }
                }

                // コレクションを置き換えてUIに通知
                var refreshedList = Apps.ToList();
                Apps = new ObservableCollection<MonitoredApp>(refreshedList);

                // 保存
                await _storageService.SaveAppsAsync(refreshedList);

                // 通知表示
                if (NotificationEnabled && outOfDateCount > 0)
                {
                    _toastService.ShowUpdateAlert(outOfDateCount);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error checking versions: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// フォーム入力に基づいて新しいアプリを監視対象に追加します。
        /// </summary>
        [RelayCommand]
        private async Task AddAppAsync()
        {
            if (string.IsNullOrWhiteSpace(NewAppName)) return;

            var newApp = new MonitoredApp
            {
                Name = NewAppName,
                CurrentVersion = NewCurrentVersion,
                CheckType = NewCheckType,
                CheckParameter = NewCheckParameter,
                AdditionalParameter = NewAdditionalParameter,
                LastChecked = null
            };

            Apps.Add(newApp);
            await _storageService.SaveAppsAsync(Apps.ToList());

            // フォームのクリア
            NewAppName = string.Empty;
            NewCurrentVersion = "1.0.0";
            NewCheckParameter = string.Empty;
            NewAdditionalParameter = string.Empty;
        }

        /// <summary>
        /// 選択されたアプリを削除します。
        /// </summary>
        [RelayCommand]
        private async Task DeleteAppAsync()
        {
            if (SelectedApp == null) return;

            Apps.Remove(SelectedApp);
            await _storageService.SaveAppsAsync(Apps.ToList());
            SelectedApp = null;
        }

        /// <summary>
        /// 設定を保存します。
        /// </summary>
        [RelayCommand]
        private async Task SaveSettingsAsync()
        {
            var settings = new AppSettings
            {
                Language = Language,
                CheckIntervalMinutes = CheckIntervalMinutes,
                NotificationEnabled = NotificationEnabled,
                RunAtStartup = RunAtStartup
            };

            await _storageService.SaveSettingsAsync(settings);
            
            // 言語切替を適用
            LocalizationService.SetCulture(Language);
        }

        // 利用可能な言語リスト
        public string[] AvailableLanguages { get; } = new[] { "ja-JP", "en-US" };

        // 利用可能なチェックタイプ（監視タイプ）リスト
        public VersionCheckType[] AvailableCheckTypes { get; } = (VersionCheckType[])Enum.GetValues(typeof(VersionCheckType));

        // ローカライズ用のバインディングプロパティ
        public string WindowTitle => LocalizationService.GetString("WindowTitle", Language);
        public string AppListHeader => LocalizationService.GetString("AppListHeader", Language);
        public string SettingsHeader => LocalizationService.GetString("SettingsHeader", Language);
        public string LanguageLabel => LocalizationService.GetString("LanguageLabel", Language);
        public string CheckIntervalLabel => LocalizationService.GetString("CheckIntervalLabel", Language);
        public string NotificationLabel => LocalizationService.GetString("NotificationLabel", Language);
        public string RunAtStartupLabel => LocalizationService.GetString("RunAtStartupLabel", Language);
        public string CheckNowButton => LocalizationService.GetString("CheckNowButton", Language);
        public string AddAppButton => LocalizationService.GetString("AddAppButton", Language);
        public string AppNameLabel => LocalizationService.GetString("AppNameLabel", Language);
        public string CurrentVersionLabel => LocalizationService.GetString("CurrentVersionLabel", Language);
        public string LatestVersionLabel => LocalizationService.GetString("LatestVersionLabel", Language);
        public string CheckTypeLabel => LocalizationService.GetString("CheckTypeLabel", Language);
        public string ParameterLabel => LocalizationService.GetString("ParameterLabel", Language);
        public string AddButton => LocalizationService.GetString("AddButton", Language);
        public string DeleteButton => LocalizationService.GetString("DeleteButton", Language);

        partial void OnLanguageChanged(string value)
        {
            // 言語が変わったタイミングで全テキストプロパティの更新を通知
            OnPropertyChanged(nameof(WindowTitle));
            OnPropertyChanged(nameof(AppListHeader));
            OnPropertyChanged(nameof(SettingsHeader));
            OnPropertyChanged(nameof(LanguageLabel));
            OnPropertyChanged(nameof(CheckIntervalLabel));
            OnPropertyChanged(nameof(NotificationLabel));
            OnPropertyChanged(nameof(RunAtStartupLabel));
            OnPropertyChanged(nameof(CheckNowButton));
            OnPropertyChanged(nameof(AddAppButton));
            OnPropertyChanged(nameof(AppNameLabel));
            OnPropertyChanged(nameof(CurrentVersionLabel));
            OnPropertyChanged(nameof(LatestVersionLabel));
            OnPropertyChanged(nameof(CheckTypeLabel));
            OnPropertyChanged(nameof(ParameterLabel));
            OnPropertyChanged(nameof(AddButton));
            OnPropertyChanged(nameof(DeleteButton));
        }
    }
}
