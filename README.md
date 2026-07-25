# WinPicker v0.75

[English](#english)

## 日本語

WinPicker は、複数モニター上のウィンドウをミニマップから選択し、指定したモニターへ呼び戻せる Windows 11 用タスクトレイユーティリティです。

![WinPickerのメインパネル](./_docs/images/MainPanel.png)

## v0.75 の主な更新

- GitHub Release を利用した非同期アップデート確認を追加しました。
- トレイ通知と手動の「アップデートを確認」メニューを追加しました。
- 日本語・英語対応のアップデート詳細、ダウンロード進捗、完了画面を追加しました。
- Downloads フォルダーへのキャンセル可能なダウンロードに対応しました。
- GitHub HTTPS URL の検証、安全なファイル名処理、任意の SHA-256 検証を追加しました。
- 一定時間マウス操作がない場合、指定モニター中央へカーソルを移動する設定を追加しました。
- アイドル時カーソル移動ログのコンパイルエラーを修正しました。

## 主な機能

- `Win + Alt + Space` でピッカーを表示・非表示
- `Win + Alt + Z` で直前のウィンドウ移動を復元
- `Win + Alt + P` で全モニターのスクリーンショットを保存
- ミニマップと右側一覧からウィンドウを選択して移動
- `Win + Alt + 1`～`9` / `A`～`Z` で一覧のウィンドウを直接操作
- ウィンドウ位置とデスクトップアイコン配置の保存・復元
- モニター別スクリーンセーバー、最小化・復元、Tapo 電源制御
- GitHub Release のアップデート確認、ダウンロード、SHA-256 検証
- 日本語 Windows では日本語、それ以外では英語 UI

## 必要環境

- Windows 11
- .NET 8
- ビルドする場合は Visual Studio 2022 または .NET 8 SDK

## ビルド

```powershell
dotnet build .\WinPicker.sln -c Release
```

自己完結型の単一 EXE を発行する場合:

```powershell
dotnet publish .\WinPicker\WinPicker.csproj -c Release -r win-x64 `
  --self-contained true `
  /p:PublishSingleFile=true `
  /p:PublishTrimmed=false `
  /p:IncludeNativeLibrariesForSelfExtract=true `
  /p:EnableCompressionInSingleFile=true
```

設定とログは `%APPDATA%\Cyfomix\WinPicker` に保存されます。

## ダウンロード

最新版は [GitHub Releases](https://github.com/cyfomix-ui/WinPicker/releases/latest) からダウンロードできます。

詳しい操作方法と変更履歴は [WinPicker/README.md](WinPicker/README.md) を参照してください。

## TapoCtrl 連携

モニター電源制御には [TapoCtrl](https://github.com/cyfomix-ui/TapoCtrl) の HTTP API を利用できます。API には認証がないため、信頼できる LAN 以外へ直接公開しないでください。

## English

WinPicker is a Windows 11 task-tray utility for selecting windows from a multi-monitor minimap and bringing them to a chosen monitor.

## What's new in v0.75

- Added asynchronous update checks through the latest published GitHub Release.
- Added tray notifications and a manual **Check for updates** command.
- Added bilingual update details, download progress, and completion windows.
- Added cancellable downloads to the user's Downloads folder.
- Added GitHub HTTPS URL validation, safe file-name handling, and optional SHA-256 verification.
- Added an option to move the cursor to the target monitor center after a configurable idle period.
- Fixed the idle cursor movement logging compile error.

## Key features

- Show or hide the picker with `Win + Alt + Space`
- Restore the previous move with `Win + Alt + Z`
- Capture all monitors with `Win + Alt + P`
- Select and move windows from the minimap or window list
- Directly select listed windows with `Win + Alt + 1`–`9` / `A`–`Z`
- Save and restore window geometry and desktop icon layouts
- Per-monitor screen savers, minimize/restore, and Tapo power control
- GitHub Release update checks, downloads, and SHA-256 verification
- Japanese UI on Japanese Windows and English UI elsewhere

Download the latest build from [GitHub Releases](https://github.com/cyfomix-ui/WinPicker/releases/latest).

See [WinPicker/README.md](WinPicker/README.md) for detailed controls, settings, and change history. See [ASSETS_LICENSE.md](ASSETS_LICENSE.md) for bundled asset terms.
