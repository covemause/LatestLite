using System;
using System.IO;
using System.Threading.Tasks;
using LatestLite.Core.Models;

namespace LatestLite.Core.Services
{
    public class VersionCheckService
    {
        private readonly ScriptExecutor _executor;
        private readonly string _scriptsDirectory;

        public VersionCheckService(ScriptExecutor executor)
        {
            _executor = executor ?? throw new ArgumentNullException(nameof(executor));
            
            // 実行バイナリ出力ディレクトリの下にある "scripts" フォルダをデフォルトとする
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _scriptsDirectory = Path.Combine(baseDir, "scripts");
            
            // 開発環境用のフォールバック (bin/Debug/netX.X-windows/ からリポジトリルートの scripts を探す)
            if (!Directory.Exists(_scriptsDirectory))
            {
                var parent = Directory.GetParent(baseDir);
                for (int i = 0; i < 4 && parent != null; i++)
                {
                    var checkPath = Path.Combine(parent.FullName, "scripts");
                    if (Directory.Exists(checkPath))
                    {
                        _scriptsDirectory = checkPath;
                        break;
                    }
                    parent = parent.Parent;
                }
            }
        }

        /// <summary>
        /// アプリ設定をもとに最新バージョンをチェックします。
        /// </summary>
        public async Task<string> CheckLatestVersionAsync(MonitoredApp app)
        {
            string scriptPath;
            string arguments;

            switch (app.CheckType)
            {
                case VersionCheckType.GitHub:
                    scriptPath = Path.Combine(_scriptsDirectory, "Get-GitHubLatest.ps1");
                    arguments = $"-repo \"{app.CheckParameter}\"";
                    break;

                case VersionCheckType.WinGet:
                    scriptPath = Path.Combine(_scriptsDirectory, "Get-WinGetVersion.ps1");
                    arguments = $"-appId \"{app.CheckParameter}\"";
                    break;

                case VersionCheckType.WebScrape:
                    scriptPath = Path.Combine(_scriptsDirectory, "Get-WebScrapeVersion.ps1");
                    // エスケープや二重引用符のパース問題を防ぐための引数渡し
                    arguments = $"-url \"{app.CheckParameter}\" -regex \"{app.AdditionalParameter}\"";
                    break;

                case VersionCheckType.CustomScript:
                    scriptPath = app.CustomScriptPath;
                    arguments = app.CheckParameter;
                    break;

                default:
                    throw new NotSupportedException($"CheckType '{app.CheckType}' is not supported.");
            }

            return await _executor.ExecutePowerShellScriptAsync(scriptPath, arguments);
        }
    }
}
