# LatestLite 概要設計書

## 1. 文書の目的

本書は、LatestLite のソースコードを分析し、システム全体の構成、主要機能、処理フロー、データ構造、運用上の制約を概要レベルで整理したものである。

## 2. システム概要

LatestLite は、クライアント・サーバー型のシステムとして、監視対象アプリケーションと最新バージョン情報をサーバーで一元管理する。

- サーバーが監視対象アプリと最新バージョン取得方式を管理する
- サーバーが定期的または要求に応じて最新バージョンを取得する
- クライアントがサーバーへ監視対象アプリと最新バージョン情報を問い合わせる
- クライアントが現在バージョンと最新バージョンを比較し、更新通知を表示する

- 対象OS: Windows
- 開発プラットフォーム: .NET 10 / WPF
- クライアントアーキテクチャ: 2プロジェクト構成、MVVM
- サーバーアーキテクチャ: REST API、バージョン取得ジョブ
- クライアント設定保存形式: JSON
- サーバー保存形式: データベース（推奨）
- クライアント・サーバー間通信方式: REST API / JSON
- バージョン取得方式:
  - GitHub Releases API
  - WinGet
  - Webスクレイピング
  - ユーザー指定のPowerShellスクリプト

## 3. プロジェクト構成

```text
LatestLite/
├── LatestLite.slnx
├── README.md
├── Makeup.md
└── src/
    ├── LatestLite.App/       # WPF UI、常駐制御、通知、画面ロジック
    ├── LatestLite.Core/      # クライアント共通モデル、API通信、設定保存
    └── LatestLite.Server/    # REST API、監視対象管理、バージョン取得ジョブ
```

### 3.1 LatestLite.App

WPFによるユーザーインターフェースと、Windows常駐・通知に関する実装を担当する。

主な責務は次のとおりである。

- アプリケーション起動時の初期化
- 定期バージョンチェックのタイマー制御
- タスクトレイ常駐とウィンドウ表示制御
- Windowsトースト通知
- 日本語・英語リソースを利用した多言語表示
- 監視対象アプリおよび設定画面の操作

### 3.2 LatestLite.Core

UIから独立したデータモデルと共通サービスを提供する。

主な責務は次のとおりである。

- クライアント設定の保持
- JSONによるクライアント設定の保存
- サーバーREST APIの呼び出し
- サーバーから取得した監視対象アプリと最新バージョンの保持
- クライアントの現在バージョンとの比較

### 3.3 LatestLite.Server

サーバーは監視対象アプリの登録情報、最新バージョン取得方式、取得結果を一元管理する。

主な責務は次のとおりである。

- 監視対象アプリの管理APIを提供
- バージョン取得方式とパラメータの管理
- 定期バージョン取得ジョブの実行
- API要求時の最新バージョン取得またはキャッシュ済み結果の返却
- 取得日時、取得結果、取得失敗情報の記録
- 認証方式を導入する場合のクライアント認証・認可

## 4. 全体構成

```mermaid
flowchart LR
    U[ユーザー] --> MW[MainWindow / WPF]
    MW --> VM[MainViewModel]
    VM --> API[LatestLite API Client]
    VM --> ST[StorageService]
    APP[App 起動・タイマー] --> API
    APP --> ST
    APP --> TN[ToastNotificationService]
    API -->|HTTPS / JSON| SRV[LatestLite.Server]
    SRV --> VC[Server VersionCheckService]
    VC --> SE[ScriptExecutor]
    SE --> PS[PowerShell]
    PS --> GH[GitHub Releases]
    PS --> WG[WinGet]
    PS --> WEB[Webページ]
    PS --> CUSTOM[カスタムスクリプト]
    SRV --> DB[(Server Database)]
    ST --> JSON[(LocalAppData / settings.json)]
```

## 5. 主要機能

### 5.1 監視対象アプリの登録

監視対象アプリはサーバーで管理する。クライアント画面はサーバーAPIを介して一覧取得、登録、更新、削除を行う。

| 項目 | 説明 |
|---|---|
| アプリ名 | 表示用名称 |
| チェック種別 | GitHub、WinGet、WebScrape、CustomScript |
| チェックパラメータ | リポジトリ名、AppID、URLなど |
| 追加パラメータ | Webスクレイピング用正規表現またはスクリプト補助引数 |
| カスタムスクリプトパス | CustomScript選択時の実行ファイルパス |

サーバーは監視対象アプリ、取得方式、取得結果、最終取得日時をデータベースに保存する。クライアントが把握する現在バージョンはクライアント固有の設定・端末情報として管理する。

### 5.2 バージョンチェック

サーバー側でバージョン取得処理を実行する。クライアントはサーバーから監視対象アプリと最新バージョンを取得し、自身の現在バージョンと比較する。

```mermaid
sequenceDiagram
    participant User as ユーザー
    participant VM as MainViewModel
    participant API as API Client
    participant SRV as LatestLite.Server
    participant VC as Server VersionCheckService
    participant PS as PowerShell
    participant DB as Database

    User->>VM: 全件チェック実行または定期チェック
    VM->>API: GET /api/apps
    API->>SRV: HTTPリクエスト
    SRV->>DB: 監視対象アプリと最新結果を取得
    DB-->>SRV: アプリ一覧
    SRV-->>API: アプリ一覧と最新バージョン
    API-->>VM: アプリ一覧
    VM->>VM: クライアントの現在バージョンと比較
    VM-->>User: 更新件数の通知
```

サーバーの `VersionCheckService` は、監視対象の `CheckType` に応じて実行スクリプトと引数を決定する。

| チェック種別 | 実行スクリプト | 主な引数 |
|---|---|---|
| GitHub | Get-GitHubLatest.ps1 | owner/repo |
| WinGet | Get-WinGetVersion.ps1 | WinGet AppID |
| WebScrape | Get-WebScrapeVersion.ps1 | URL、正規表現 |
| CustomScript | ユーザー指定 | CheckParameterを引数として使用 |

### 5.3 バージョン比較

クライアントはサーバーから取得した最新バージョンと、ローカルまたはクライアント管理の現在バージョンを比較する。

- 先頭の `v` を除いた文字列を `System.Version` として解析できる場合は数値比較
- パースできない場合は文字列を大文字小文字を区別せず比較
- 一方が空の場合は、比較不能として最新とみなさず更新通知対象外

### 5.4 定期チェック

サーバーとクライアントで定期処理を分離する。

- サーバー: 登録された監視対象アプリの最新バージョン取得を定期ジョブで実行し、データベースへ保存する
- クライアント: サーバーへ一覧を問い合わせ、現在バージョンとの比較と通知を定期または手動で実行する

- デフォルト間隔: 1,440分（24時間）
- デフォルト通知: 有効
- クライアント設定保存先: `%LocalAppData%\LatestLite\settings.json`

バックグラウンド処理完了後、サーバー取得結果を画面へ反映する。サーバーへの問い合わせに失敗した場合は、直前に取得したキャッシュを表示するか、更新状態を「確認不可」として画面へ通知する。どちらを採用するかは運用要件確定時に決定する。

### 5.5 タスクトレイ常駐

- ウィンドウの閉じるボタンを押すとアプリケーションは終了せず、ウィンドウを非表示にする
- タスクトレイアイコンをダブルクリックするとウィンドウを再表示する
- タスクトレイのコンテキストメニューからウィンドウ表示またはアプリ終了を選択できる

### 5.6 通知

更新対象が1件以上ある場合、Windowsトースト通知を表示する。

- 手動チェックとバックグラウンドチェックの両方で通知
- `NotificationEnabled` が有効な場合のみ通知
- 通知作成は `Microsoft.Toolkit.Uwp.Notifications` を使用

### 5.7 多言語対応

`.resx` リソースと `CultureInfo.CurrentUICulture` を使用する。

- 日本語: ja-JP
- 英語: en-US
- 設定変更時にカルチャを切り替え、関連する画面表示プロパティを更新

### 5.8 REST API

クライアント・サーバー間はREST/JSONで連携する。認証方式は運用要件確定時に決定するが、通信は原則HTTPSとする。

| メソッド | エンドポイント | 用途 |
|---|---|---|
| GET | `/api/apps` | 監視対象アプリと最新バージョン一覧を取得 |
| GET | `/api/apps/{id}` | 指定監視対象アプリを取得 |
| POST | `/api/apps` | 監視対象アプリを登録 |
| PUT | `/api/apps/{id}` | 監視対象アプリを更新 |
| DELETE | `/api/apps/{id}` | 監視対象アプリを削除 |
| POST | `/api/apps/{id}/check` | 指定アプリの最新バージョンを即時取得 |
| POST | `/api/apps/check` | 登録済み全アプリの最新バージョンを即時取得 |
| GET | `/api/apps/{id}/history` | 最新バージョン取得履歴を取得 |

レスポンスには最低限、アプリID、アプリ名、チェック種別、チェックパラメータ、最新バージョン、最終取得日時、取得ステータスを含める。

## 6. データ設計

### 6.1 MonitoredApp

| プロパティ | 型 | 内容 |
|---|---|---|
| Id | Guid | 監視対象アプリの識別子 |
| Name | string | アプリ名 |
| LatestVersion | string | 最後に取得した最新バージョン |
| CheckType | VersionCheckType | バージョン取得方式 |
| CheckParameter | string | チェック方式固有のパラメータ |
| AdditionalParameter | string | 正規表現や補助パラメータ |
| CustomScriptPath | string | カスタムスクリプトのパス |
| LastChecked | DateTime? | 最終チェック日時 |
| LastCheckStatus | string | 最終取得の成功・失敗状態 |
| WebsiteUrl | string | WebサイトURL用の補助情報 |

クライアント側では、端末ごとの現在バージョンを `ClientMonitoredApp` またはクライアント設定として保持する。サーバーの `MonitoredApp.CurrentVersion` は管理対象外とする。

### 6.2 AppSettings

| プロパティ | 型 | デフォルト |
|---|---|---|
| Language | string | ja-JP |
| CheckIntervalMinutes | int | 1440 |
| RunAtStartup | bool | true |
| NotificationEnabled | bool | true |

### 6.3 永続化

サーバーは監視対象アプリ、最新バージョン取得方式、最新取得結果、取得履歴をデータベースで管理する。

クライアントは次の設定をローカルのJSONファイルで管理する。

- `<LocalApplicationData>/LatestLite/settings.json`
- サーバー接続先
- 通知設定
- チェック間隔
- 言語設定
- 必要に応じた端末ごとの現在バージョン

クライアント側のJSON読み込み失敗はデフォルト設定へフォールバックする。サーバーの監視対象アプリ一覧はローカルの永続データとして扱わず、原則としてAPIから取得する。オフライン表示が必要な場合は別途キャッシュ形式と有効期限を設計する。

## 7. クラス関係

```mermaid
classDiagram
    class App {
      +OnStartup()
      +ExecuteBackgroundCheckAsync()
      +OnExit()
    }
    class MainWindow
    class MainViewModel {
      +CheckAllAsync()
      +AddAppAsync()
      +DeleteAppAsync()
      +SaveSettingsAsync()
    }
    class MonitoredApp
    class ClientMonitoredApp
    class AppSettings
    class LatestLiteApiClient
    class StorageService
    class TrayIconService
    class ToastNotificationService
    class LocalizationService
    class ServerVersionCheckService
    class ScriptExecutor
    class AppRepository

    App --> MainWindow
    App --> LatestLiteApiClient
    App --> StorageService
    App --> ToastNotificationService
    MainWindow --> MainViewModel
    MainWindow --> TrayIconService
    MainViewModel --> MonitoredApp
    MainViewModel --> ClientMonitoredApp
    MainViewModel --> LatestLiteApiClient
    MainViewModel --> StorageService
    MainViewModel --> ToastNotificationService
    LatestLiteApiClient --> MonitoredApp
    StorageService --> AppSettings
    ServerVersionCheckService --> ScriptExecutor
    ServerVersionCheckService --> MonitoredApp
    AppRepository --> MonitoredApp
```

## 8. エラー処理

- サーバーのスクリプトファイルが存在しない場合、取得失敗として記録し、クライアントへエラー状態を返す
- サーバーのPowerShell終了コードが0以外の場合、標準エラーを取得履歴に記録する
- 個別アプリのサーバー取得失敗は、当該アプリのみ失敗状態とし、全件処理を継続する
- API通信失敗時はクライアントへ接続エラーを通知し、更新チェックを行わない
- APIタイムアウト時はキャンセルし、結果をキャッシュしない
- クライアントのJSON読み込み失敗はデフォルト設定へフォールバックする
- トースト通知の作成失敗はデバッグログへ記録する
- サーバーとクライアントの例外は各サーバーログまたはデバッグログへ記録する

## 9. 現在の実装上の制約・未完成箇所

以下はソースコードから確認できる範囲の実装上の注意点である。

1. **起動時実行設定は未実装**
   - `RunAtStartup` は保存・読込のみ行われ、Windowsのスタートアップ登録処理は実装されていない。

2. **チェック間隔の不正値検証がない**
   - `CheckIntervalMinutes` に負数やゼロが設定された場合の適切な補正処理がない。

3. **バージョン比較が簡易的**
   - プレリリース、ビルド番号、ケタ数の異なるバージョンなどを正確に比較できない可能性がある。

4. **バージョン取得処理にタイムアウトがない**
   - ネットワーク応答やスクリプトの停止により、処理が長時間ブロックされる可能性がある。

5. **スクリプト引数の構築に文字列連結を使用**
   - 引数内の引用符などによるパース異常やインジェクションリスクを完全には防げない。

6. **定期チェックの並行実行制御が弱い**
   - タイマーや手動チェックが重なると、同時に複数のチェック処理が実行される可能性がある。

7. **クライアント・サーバー間の通信仕様が未確定**
   - 認証方式、APIバージョニング、タイムアウト、リトライ、オフラインキャッシュの仕様を決定する必要がある。

8. **サーバー永続化処理の競合制御が未設計**
   - 定期チェックとAPIからの即時チェックが同時に実行される場合、取得結果の更新競合を防ぐ必要がある。

9. **サーバーエラー履歴の保存・画面表示が未設計**
   - チェック失敗をサーバーで保持し、クライアントへ取得ステータスとして返す設計が必要である。

10. **カスタムスクリプトの実行管理が未設計**
   - サーバー側でスクリプトの配置、実行権限、タイムアウト、引数検証を管理する必要がある。

11. **自動起動時の管理ウィンドウ挙動が未設計**
   - タスクトレイ常駐を前提としているが、OSログオン時にウィンドウを表示せず常駐させる設計は実装されていない。

## 10. 推奨する将来拡張

- バージョン比較ライブラリまたはセマンティックバージョン比較の導入
- チェック処理のタイムアウト、キャンセル、並行実行防止
- 永続化の原子的書き込みと競合防止
- チェック結果・エラー履歴の画面表示
- Windowsスタートアップ登録と解除機能の実装
- スクリプト引数を配列または構造化引数として安全に渡す方式への変更
- サーバー用リポジトリ層とデータベース移行対応の追加
- クライアント・サーバーAPIの認証、認可、バージョニング、レート制限の導入
- サーバー取得結果のキャッシュ有効期限とクライアントオフラインキャッシュ方式の検討
- ユニットテストとスクリプト連携テストの整備
- サーバーとクライアントのAPI結合テストおよび障害試験の整備
