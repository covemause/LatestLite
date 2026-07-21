using System;
using Microsoft.Toolkit.Uwp.Notifications;

namespace LatestLite.App.Services
{
    public class ToastNotificationService
    {
        /// <summary>
        /// バージョンが古いアプリが存在する場合に、Windowsトースト通知を表示します。
        /// </summary>
        /// <param name="outOfDateCount">アップデートが必要なアプリの件数</param>
        public void ShowUpdateAlert(int outOfDateCount)
        {
            if (outOfDateCount <= 0) return;

            // リソースファイルから翻訳テキストを取得
            string title = LocalizationService.GetString("NotificationTitle");
            string messageTemplate = LocalizationService.GetString("NotificationMessage");
            string message = string.Format(messageTemplate, outOfDateCount);

            try
            {
                new ToastContentBuilder()
                    .AddText(title)
                    .AddText(message)
                    // 必要であればアプリのアラートクリック時の引数などを追加可能
                    .AddArgument("action", "viewUpdates")
                    .Show();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to show toast notification: {ex.Message}");
            }
        }
    }
}
