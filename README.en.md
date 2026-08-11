# WinPicker v0.91

[日本語 README](README.md)

WinPicker is a Windows 11 task-tray utility for viewing windows across multiple monitors and quickly bringing a selected window to the monitor you need. Its monitor map shows the position and preview of each window, and you can choose a window from either the map or the list on the right.

![WinPicker main panel](_docs/images/MainPanel.png)

## What's new in v0.91

Since v0.77, the main improvements have focused on monitor management.

- The right panel can now switch between the window list and a monitor list.
- The monitor list shows power state, monitor number, automatic power control, Tapo IP, time until the saver starts, and saver type.
- The monitor list supports horizontal scrolling, scrollbar dragging, and map highlighting that follows the hovered row.
- Double-click a monitor on the map or a row in the monitor list to manually toggle its Tapo power.
- Monitor name, Tapo IP, and the `Saver:` countdown are consolidated into an overlay inside each monitor.
- The `Saver:` countdown is yellow at 10 minutes or less, pink at 3 minutes or less, and white otherwise.
- Window-list and monitor-list row heights were adjusted to prevent clipped text on high-DPI displays.
- Automatic Tapo On / Off runs only when power control is enabled for that monitor. Manual control remains available independently.

See the versioned change records under [`_docs`](./_docs/) for details.

## Key features

- Dark monitor minimap for viewing monitors and windows at a glance
- Move a window selected from the map or list to a designated monitor
- Window previews, titles, process names, and minimized-state indicators
- Save and restore window geometry and desktop icon layouts
- Capture a screenshot of all monitors
- Per-monitor screen savers with optional suppression while media is visible
- Automatic and manual monitor power control through TapoCtrl
- Option to include MvSticky notes in the picker
- GitHub Releases update checks, downloads, and SHA-256 verification
- Japanese UI on Japanese Windows and English UI elsewhere

## Basic controls

WinPicker stays in the task tray after launch. Left-click its tray icon or use the show hotkey to open the picker.

| Action | Default key / mouse control |
|---|---|
| Show or hide the picker | `Win + Alt + Space` |
| Undo the most recent window move | `Win + Alt + Z` |
| Capture all monitors | `Win + Alt + P` |
| Select a list item directly | `Win + Alt + 1`–`9` / `A`–`Z` (enable in Settings) |
| Bring back the selected window | `Enter` or left-click |
| Change selection | `Tab` / `Shift + Tab` / arrow keys |
| Refresh the list | `F5` |
| Close the picker | `Esc` |
| Set the destination monitor | Right-click a monitor |
| Toggle monitor power | Double-click a configured monitor or monitor-list row |
| Scroll the monitor list horizontally | `Shift + mouse wheel` or the bottom scrollbar |

Hotkeys, popup placement, destination monitor, and picker behavior can be changed from **Settings** in the tray menu.

## Requirements

- Windows 11
- Distributed build: no separate .NET runtime installation is required
- Building from source: .NET 8 SDK, or Visual Studio 2022 with the **.NET desktop development** workload

## Download

Download the latest version from [GitHub Releases](https://github.com/cyfomix-ui/WinPicker/releases/latest).

Extract the distribution ZIP and run `WinPicker.exe`. If Windows SmartScreen appears on first launch, verify the publisher information and download source before continuing.

## Build

Release build:

```powershell
dotnet build .\WinPicker.sln -c Release
```

Publish a self-contained single executable:

```powershell
dotnet publish .\WinPicker\WinPicker.csproj -c Release -r win-x64 `
  --self-contained true `
  /p:PublishSingleFile=true `
  /p:PublishTrimmed=false `
  /p:IncludeNativeLibrariesForSelfExtract=true `
  /p:EnableCompressionInSingleFile=true
```

You can also publish with `Build.ps1 -NoRun`. Settings and logs are stored under `%APPDATA%\Cyfomix\WinPicker`.

## TapoCtrl integration

Monitor power control uses the HTTP API provided by [TapoCtrl](https://github.com/cyfomix-ui/TapoCtrl). Set the control URL in Settings, then configure the target IP and automatic power control from the monitor's context menu.

The TapoCtrl API has no authentication. Use it only on a trusted LAN and never expose it directly to the internet.

## Notes

- Window previews are best-effort snapshots produced through Windows APIs. GPU-rendered, video, or protected windows may appear black or stale.
- Moving an elevated window may require running WinPicker as administrator as well.
- Full-screen games and some special windows may not be movable.
- Desktop icon layout restoration is best-effort because it depends on Windows Explorer internals.

## License

Source code and branded assets have different usage terms. See [ASSETS_LICENSE.md](ASSETS_LICENSE.md) for details.
