using System;

namespace LatestLite.Core.Models
{
    public enum VersionCheckType
    {
        GitHub,
        WinGet,
        WebScrape,
        CustomScript
    }

    public class MonitoredApp
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string CurrentVersion { get; set; } = string.Empty;
        public string LatestVersion { get; set; } = string.Empty;
        public VersionCheckType CheckType { get; set; } = VersionCheckType.GitHub;
        
        /// <summary>
        /// パラメータ (GitHubの "owner/repo"、WinGetの AppID、WebScrapeの URL等)
        /// </summary>
        public string CheckParameter { get; set; } = string.Empty;
        
        /// <summary>
        /// カスタムスクリプトの場合の追加パラメータや正規表現パターン等
        /// </summary>
        public string AdditionalParameter { get; set; } = string.Empty;

        /// <summary>
        /// カスタムスクリプトを指定する場合のスクリプトパス
        /// </summary>
        public string CustomScriptPath { get; set; } = string.Empty;

        public DateTime? LastChecked { get; set; }
        public string WebsiteUrl { get; set; } = string.Empty;

        public bool IsUpToDate
        {
            get
            {
                if (string.IsNullOrEmpty(CurrentVersion) || string.IsNullOrEmpty(LatestVersion))
                    return true;

                // 簡易バージョン比較
                if (Version.TryParse(CurrentVersion.TrimStart('v'), out var current) &&
                    Version.TryParse(LatestVersion.TrimStart('v'), out var latest))
                {
                    return current >= latest;
                }

                // パースできない場合は文字列比較
                return CurrentVersion.Trim().Equals(LatestVersion.Trim(), StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
