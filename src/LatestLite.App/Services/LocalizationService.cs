using System;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace LatestLite.App.Services
{
    public static class LocalizationService
    {
        private static ResourceManager _resourceManager;

        static LocalizationService()
        {
            // アセンブリ名 + Resources フォルダパス + リソース名
            _resourceManager = new ResourceManager(
                "LatestLite.App.Resources.Strings", 
                Assembly.GetExecutingAssembly()
            );
        }

        /// <summary>
        /// 現在のスレッドのカルチャ（CurrentUICulture）に従って文字列リソースを取得します。
        /// </summary>
        public static string GetString(string key)
        {
            try
            {
                return _resourceManager.GetString(key) ?? $"?{key}?";
            }
            catch
            {
                return $"?{key}?";
            }
        }

        /// <summary>
        /// 指定したカルチャに従って文字列リソースを取得します。
        /// </summary>
        public static string GetString(string key, string cultureName)
        {
            try
            {
                var culture = CultureInfo.CreateSpecificCulture(cultureName);
                return _resourceManager.GetString(key, culture) ?? $"?{key}?";
            }
            catch
            {
                return GetString(key);
            }
        }

        /// <summary>
        /// 現在のスレッドのUIカルチャを変更します。
        /// </summary>
        public static void SetCulture(string cultureName)
        {
            try
            {
                var culture = CultureInfo.CreateSpecificCulture(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to set culture: {ex.Message}");
            }
        }
    }
}
