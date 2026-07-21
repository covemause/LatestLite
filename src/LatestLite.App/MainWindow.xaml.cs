using System.ComponentModel;
using System.Windows;
using LatestLite.App.ViewModels;
using LatestLite.App.Services;

namespace LatestLite.App
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;
        private readonly TrayIconService _trayIconService;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;

            // 常駐タスクトレイサービスの初期化
            _trayIconService = new TrayIconService(this);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            // ユーザーがウィンドウの「X」ボタンを押した際、アプリを終了せずタスクトレイに最小化する
            e.Cancel = true;
            this.Hide();
        }

        protected override void OnClosed(System.EventArgs e)
        {
            // 破棄処理
            _trayIconService?.Dispose();
            base.OnClosed(e);
        }
    }
}