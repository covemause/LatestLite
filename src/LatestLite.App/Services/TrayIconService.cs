using System;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace LatestLite.App.Services
{
    public class TrayIconService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly Window _mainWindow;

        public TrayIconService(Window mainWindow)
        {
            _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));

            // タスクトレイアイコンの設定
            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application, // 暫定的にシステム標準アイコンを使用
                Visible = true,
                Text = "LatestLite"
            };

            // ダブルクリックでメインウィンドウを表示
            _notifyIcon.DoubleClick += (s, e) => ShowMainWindow();

            // 右クリック用のコンテキストメニュー作成
            var contextMenu = new ContextMenuStrip();
            
            var openItem = new ToolStripMenuItem(LocalizationService.GetString("WindowTitle"));
            openItem.Click += (s, e) => ShowMainWindow();
            contextMenu.Items.Add(openItem);

            contextMenu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit"); // 英語固定（あるいはリソース対応）
            exitItem.Click += (s, e) => ExitApplication();
            contextMenu.Items.Add(exitItem);

            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        /// <summary>
        /// バルーン通知を表示します。
        /// </summary>
        public void ShowBallonTip(string title, string tipText, ToolTipIcon icon = ToolTipIcon.Info)
        {
            _notifyIcon.ShowBalloonTip(3000, title, tipText, icon);
        }

        private void ShowMainWindow()
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }

        private void ExitApplication()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            System.Windows.Application.Current.Shutdown();
        }

        public void Dispose()
        {
            _notifyIcon?.Dispose();
        }
    }
}
