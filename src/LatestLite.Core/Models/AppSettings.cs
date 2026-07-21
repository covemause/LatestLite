namespace LatestLite.Core.Models
{
    public class AppSettings
    {
        public string Language { get; set; } = "ja-JP";
        public int CheckIntervalMinutes { get; set; } = 1440; // 1日（24時間）
        public bool RunAtStartup { get; set; } = true;
        public bool NotificationEnabled { get; set; } = true;
    }
}
