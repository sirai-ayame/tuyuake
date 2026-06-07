
# yoake

## Goal

Windows 上で動作する、Guake 形式のドロップダウン型ターミナルを実装する。
グローバルホットキーで即座に表示し、再度同じ操作で非表示にできることを最重要要件とする。
用途は「VSCode 内ターミナルとは別に使う、横断的な小作業専用ターミナル」である。

## Primary architecture decision

本アプリは以下の技術構成を採用する。

- UI shell: C# / .NET 8 / WinUI 3
- embedded terminal view: WebView2
- terminal emulator: xterm.js
- PTY backend: Windows ConPTY
- native-terminal bridge: C# class library
- terminal frontend code: TypeScript

## Why this stack

この構成では、Windows ネイティブのウィンドウ制御とアニメーションを WinUI 3 側で扱いつつ、端末エミュレーションの難所を xterm.js に委譲できる。
ConPTY は Windows の擬似コンソール API であり、実運用上の下限は Windows 10 1809 以降になる。

xterm.js はターミナルエミュレーション、IME/CJK、各種 addon、WebGL renderer などを備えており、ゼロから端末描画系を自作するより実装リスクが大きく下がる。
WinUI 3 の Composition API は、ドロップダウン表示のような UI アニメーションを滑らかに実装する土台として適している。
WebView2 は配布時にランタイムの存在確認または同梱方針の設計が必要である。

## Product requirements

### Core requirements

- グローバルホットキーで表示/非表示をトグルできる
- ウィンドウは画面上端に吸着し、上から降りてくるように表示される
- 常駐型アプリとして動作し、呼び出し時の初動を最速化する
- 複数プロファイルを管理できる
- プロファイルごとにシェル、引数、環境変数、初期ディレクトリを定義できる
- 複数セッションをタブで保持できる
- キーボードショートカットでタブ移動、タブ生成、タブ終了ができる
- PowerShell / pwsh / cmd / WSL / MSYS2 をサポートする
- 日本語 IME を破綻させない
- フォント、テーマ、透過度、ホットキーを設定可能にする
- ウィンドウ表示中でも VSCode 等の既存開発フローを邪魔しない

### Non-functional requirements

- 示トグルは体感的に即時であること
- 入力遅延は極小であること
- セッション I/O が UI スレッドをブロックしないこと
- クラッシュ時でも設定ファイル破損を起こしにくいこと
- 未信頼なターミナル出力に対して安全側のデフォルト設定を採用すること

## Supported platform

- target OS: Windows 10 1809+ / Windows 11
- architecture: x64
- distribution target: unpackaged executable を第一候補とする
- 将来的に必要なら MSIX 配布も検討可能とする

## Project layout

```
terminal-drop-down-app/
  src/
    Tuyuake.App/                       # WinUI 3 app entry
    Tuyuake.Shell/                     # window, animation, tray, hotkey
    Tuyuake.TerminalBridge/            # ConPTY wrapper, session management
    Tuyuake.Contracts/                 # IPC contracts, DTOs, shared constants
    Tuyuake.Settings/                  # settings load/save, profile schema
    Tuyuake.WebTerminal/               # TypeScript, xterm.js, frontend UI
  tests/
    Tuyuake.TerminalBridge.Tests/
    Tuyuake.Settings.Tests/
    Tuyuake.WebTerminal.Tests/
  docs/
    architecture.md
    profiles.md
    keybindings.md
```

## Architectural principles
- 端末エミュレーションを自作しない
- Windows 固有処理はネイティブ層へ閉じ込める
- terminal frontend と native backend の責務を明確に分離する
- UI 表示制御と PTY I/O を分離する
- 設定は宣言的に持ち、プロファイル中心に管理する
- セキュリティ上危険な機能は opt-in にする

## Main components
### 1. App layer

責務:
- アプリ起動
- 依存関係注入
- 常駐制御
- ログ初期化
- 設定ロード
- Shell 起動

主担当:
- Tuyuake.App

### 2. Shell layer

責務:
- メインウィンドウ生成
- 上端ドッキング
- 表示/非表示トグル
- ドロップダウンアニメーション
- タスクトレイ常駐
- マルチモニタ対応
- フォーカス制御
- グローバルホットキー管理

主担当:
- Tuyuake.Shell

### 3. Terminal bridge layer

責務:
- ConPTY セッション生成
- 子プロセス起動
- stdin/stdout/stderr の中継
- タブごとのセッション管理
- リサイズ通知
- プロセス終了監視
- プロファイルから起動コマンドを解決

主担当:
- Tuyuake.TerminalBridge

### 4. Web terminal layer

責務:
- xterm.js 描画
- 入力イベント送信
- 受信テキスト描画
- タブ UI
- 検索、選択、コピーなどの UI 補助
- frontend 側キーバインド

主担当:
- Tuyuake.WebTerminal

### 5. Settings layer
責務:
- 設定ファイルのロード/保存
- バージョン付き設定スキーマ管理
- プロファイル定義
- テーマ定義
- ホットキー定義
- マイグレーション

主担当:
- Tuyuake.Settings

## Runtime architecture

```mermaid
flowchart TB
  App[WinUI 3 App]
  Shell[Shell Layer]
  Hotkey[Global Hotkey Manager]
  Window[Drop-down Window Manager]
  WebView[WebView2 Host]
  Frontend[xterm.js Frontend]
  Bridge[Terminal Bridge]
  Session[Session Manager]
  ConPTY[ConPTY Wrapper]
  Child[Shell Process]

  App --> Shell
  Shell --> Hotkey
  Shell --> Window
  Window --> WebView
  WebView --> Frontend
  Frontend <--> Bridge
  Bridge --> Session
  Session --> ConPTY
  ConPTY --> Child
```


## Data flow

### Show / hide flow
1. 常駐アプリがグローバルホットキーを受け取る
2. Shell layer が現在の表示状態を判定する
3. 非表示ならウィンドウを上端からアニメーション表示する
4. 表示中ならフォーカス状態に応じて非表示へ戻す

### Terminal input flow
1. ユーザーが xterm.js 上で入力する
2. frontend が入力イベントを native bridge に送る
3. native bridge が対象 ConPTY セッションへ書き込む
4. 子プロセスが結果を stdout/stderr に出力する
5. ConPTY 出力を bridge が受信する
6. frontend が xterm.js に描画する

### Session creation flow
1. ユーザーがプロファイルを選択する
2. Session Manager が起動コマンドを構築する
3. ConPTY を生成する
4. 対応する子プロセスを生成する
5. frontend 上に新規タブを作る
6. I/O 中継を開始する

## Profile model

各プロファイルは最低限以下を持つ。

```
{
  "id": "pwsh",
  "displayName": "PowerShell 7",
  "command": "pwsh.exe",
  "arguments": [],
  "workingDirectory": "%USERPROFILE%",
  "environment": {},
  "icon": "powershell",
  "defaultTabTitle": "pwsh"
}
```

想定プロファイル例:
- PowerShell 5
- PowerShell 7
- cmd
- WSL Ubuntu
- WSL Debian
- MSYS2 UCRT64 Bash

WSL 例:
```
{
  "id": "wsl-ubuntu",
  "displayName": "WSL Ubuntu",
  "command": "wsl.exe",
  "arguments": ["-d", "Ubuntu"],
  "workingDirectory": "%USERPROFILE%",
  "environment": {}
}
```

MSYS2 例:
```
{
  "id": "msys2-ucrt64",
  "displayName": "MSYS2 UCRT64",
  "command": "C:\\msys64\\usr\\bin\\bash.exe",
  "arguments": ["--login", "-i"],
  "workingDirectory": "C:\\msys64\\home\\<user>",
  "environment": {
    "MSYSTEM": "UCRT64"
  }
}
```

## Keybinding policy
- グローバル表示トグルはアプリ全体で 1 つ持つ
- タブ切り替えはアプリ内ショートカットで扱う
- デフォルトのグローバルホットキーは保守的に選ぶ
- Windows キー依存を前提にしない
- 競合時は登録失敗をユーザーへ明示する

候補デフォルト:
- Ctrl+Alt+Backquote
- Ctrl+Shift+Space

## Window behavior policy
- borderless window
- always-on-top
- 上端固定
- 高さは画面高の一定割合または固定値
- 横幅はモニタ幅いっぱい
- 表示時は前面化
- 非表示時は閉じずに退避
- ESC では閉じず、明示的なホットキーまたは設定された操作で閉じる

## Threading / async policy
- PTY 読み取りは専用バックグラウンド処理で行う
- PTY 書き込みはキュー経由で順序保証する
- UI スレッドでブロッキング I/O を行わない
- タブごとに独立したセッション状態を持つ
- 大量出力時は描画更新を適切に間引く

## Security policy
- 起動する子プロセスはユーザー権限の範囲に留める
- 既定では危険な外部作用系機能を無効にする
- クリップボード書き換え系シーケンスは opt-in とする
- ハイパーリンク起動は確認を挟める設計にする
- ログ表示専用モードでは制御シーケンス無効化余地を残す
- 設定ファイルに秘密情報を保存しない

## Rendering policy
- terminal rendering は xterm.js に委譲する
- WebGL renderer は有効化可能にする
- 問題発生時の fallback renderer を用意する
- フォントフォールバックを考慮する
- 日本語と記号の幅ずれを常に検証対象に含める

## Packaging policy
- 第一段階では unpackaged 配布を優先する
- 将来的に企業配布や自動更新要件が出たら MSIX を再評価する
- WebView2 ランタイム前提をインストーラまたは起動時チェックで吸収する

## Observability
- 構造化ログを採用する
- 少なくとも以下を記録する
  - app startup
  - hotkey registration result
  - profile resolution
  - session start / stop
  - process exit code
  - ConPTY creation failure
  - frontend/backend bridge error

## Testing strategy
- settings schema の単体テスト
- profile resolution の単体テスト
- ConPTY wrapper の統合テスト
- タブ生成/終了の UI テスト
- 日本語 IME 手動検証
- PowerShell / WSL / MSYS2 実機確認
- 大量出力時の負荷確認
- マルチモニタ表示確認
- display/hide の連打耐性確認

## Explicitly out of scope for v1
- Linux / macOS 対応
- 分割ペイン
- tmux 互換レベルの高度なマルチプレクサ機能
- 画像表示プロトコル対応
- SSH クライアント内蔵
- 端末エミュレータの自前実装
- プラグインシステムの一般公開

## Implementation order
1. WinUI 3 shell と常駐起動
2. ローバルホットキー登録
3. ドロップダウン表示/非表示アニメーション
4. WebView2 埋め込み
5. xterm.js 表示
6. 1 セッションの ConPTY 接続
7. プロファイル管理
8. タブ管理
9. 設定保存
10. セキュリティ既定値の調整
11. 配布対応
12. 安定化

## Definition of done for v1
- ホットキーで即時表示/非表示できる
- PowerShell / WSL / MSYS2 の 3 系統で正常動作する
- タブ切り替えをキーボードのみで完結できる
- 日本語 IME で実用上破綻しない
- 異常終了時にアプリ全体が巻き込まれにくい
- 設定ファイルで日常利用に必要なカスタマイズが可能
- 未信頼出力に対して危険側デフォルトになっていない

## 実装の進め方

t_wada が薦める開発方針に沿って、計画を立ててステップバイステップに進めてください。
