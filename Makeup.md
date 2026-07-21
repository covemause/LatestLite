# LatestLite プログラム構成案

## 1. 推奨する技術スタック
*   **メイン言語 & プラットフォーム**: C# / .NET 9.0 (または .NET 8.0)
*   **UIフレームワーク**: **WPF (Windows Presentation Foundation)**
    *   *選定理由*: Windows専用の常駐アプリ（タスクトレイ最小化、トースト通知）を安定して実装でき、Windows Formsよりもモダンな画面設計が可能です。
    *   *UIライブラリ*: `Wpf.Ui` または `MaterialDesignInXamlToolKit` （モダンで洗練されたデザインを実現するため）
*   **デザインパターン**: **MVVM (Model-View-ViewModel)**
    *   `CommunityToolkit.Mvvm` パッケージを導入し、データバインディングと疎結合な設計を行います。
*   **データ保存層 (ローカル管理)**: **SQLite** (Microsoft.Data.Sqlite) or **JSONファイル**
    *   *選定理由*: 監視対象のアプリ数（数十〜数百件程度）を考慮するとJSONでも十分ですが、更新頻度や履歴管理を考慮してSQLiteを導入すると堅牢になります。
*   **シェル実行エンジン**: PowerShell (C#の `Process` 経由、または `System.Management.Automation`)
    *   PowerShellスクリプト (`.ps1`) を呼び出し、任意のURLやコマンドから最新バージョンを取得・出力させ、C#側でキャッチします。

---

## 2. ディレクトリ・プロジェクト構成案

クリーンで保守性の高い **WPFアプリプロジェクト** と **コアロジックライブラリ** の2プロジェクト構成を推奨します。

```text
LatestLite/
├── LatestLite.sln                     # ソリューションファイル
├── src/
│   ├── LatestLite.App/                # ① メインUI・常駐制御プロジェクト (WPF)
│   │   ├── App.xaml / App.xaml.cs     # アプリ起動・サービス初期化
│   │   ├── MainWindow.xaml            # メイン画面（アプリ一覧・設定変更）
│   │   ├── ViewModels/                # 画面ロジック
│   │   │   ├── MainViewModel.cs       # アプリ一覧表示・チェック実行指示
│   │   │   └── SettingsViewModel.cs   # タイミング設定、言語切り替え
│   │   ├── Views/
│   │   ├── Services/                  # UI固有サービス
│   │   │   ├── TrayIconService.cs     # タスクトレイ常駐・右クリックメニュー制御
│   │   │   └── ToastNotification.cs  # Windowsトースト通知の表示
│   │   └── Resources/                 # 多言語対応
│   │       ├── Strings.resx           # デフォルト (日本語/英語)
│   │       └── Strings.en.resx        # 英語用リソース
│   │
│   └── LatestLite.Core/               # ② コアロジックプロジェクト (Class Library)
│       ├── Models/
│       │   ├── MonitoredApp.cs        # 監視対象アプリデータモデル
│       │   └── AppSettings.cs         # 起動頻度や言語などの設定モデル
│       ├── Services/
│       │   ├── ScriptExecutor.cs      # PowerShellスクリプト実行エンジン
│       │   ├── VersionCheckService.cs # バージョン取得のオーケストレーター
│       │   └── StorageService.cs      # SQLite/JSONによる設定・アプリ情報の読み書き
│       └── Common/
│
└── scripts/                           # ③ バージョン取得用プリセットスクリプト群
    ├── Get-GitHubLatest.ps1           # GitHub APIから特定リポジトリの最新版取得
    ├── Get-WinGetVersion.ps1          # Microsoft WinGetを用いて最新版取得
    └── Get-WebScrapeVersion.ps1       # 特定Webページを簡易スクレイピングして取得
```

---

## 3. 主要機能の実現ロジック

### ① バージョン取得（Scriptとの連携）
C#側からPowerShellプロセスを非同期で実行し、標準出力からバージョン番号（例: `1.2.3`）を収集します。
*   **C#側**:
    監視対象アプリごとに「実行するスクリプトパス」と「引数（例: URLやGitHubリポジトリ名）」を保存しておきます。
*   **PowerShell側**:
    引数を受け取り、インターネット上から最新のバージョン名を取得し、`Write-Output` で出力するシンプルな構造にします。

### ② 常駐化と監視タイミングの設定
*   アプリ起動時、および設定されたサイクル（毎日/毎週/指定時間ごと）でバックグラウンド実行する `PeriodicTimer` (C# 6以降) をバックグラウンドスレッドで回します。
*   「閉じる」ボタンが押された場合、アプリを終了せずタスクトレイに最小化します。

### ③ アラート表示
*   ローカルの「現在バージョン」 < 取得した「最新バージョン」 の場合に、タスクトレイからバルーンチップ、あるいは `Microsoft.Toolkit.Uwp.Notifications` を用いたWindows標準のトースト通知でアラートを表示します。

### ④ 多言語対応 (Localization)
*   .NET標準の `.resx` ファイル資源を利用します。
*   UI内の各種ラベルや通知メッセージは、選択された言語（`Thread.CurrentThread.CurrentUICulture`）に基づいて自動的に切り替わるようにします。
