<img src="native/ScreenTree.png" alt="ScreenTree" width="72">

# ScreenTree

**Created and designed by [Ranjan Vishwakarma](https://github.com/ranjanvish)** · [हिंदी में पढ़ें](README.hi.md) · [MIT License](LICENSE)

ScreenTree is a Windows desktop app that shows where your screen time goes. It tracks the app in focus, keeps seven local calendar days of history and shows PC power events alongside app usage.

![ScreenTree overview with sample data](docs/home.png)

## What gets counted

- **App time** follows the foreground window. Switching from Chrome to File Explorer stops the Chrome timer.
- **Inactive time** starts at the last input once the configured delay has passed. The default is five minutes. Supported media playback and per-app reading or gaming exceptions can keep foreground time active.
- **PC Activity** estimates awake, off and sleep periods from Windows events and recorder history. Unverified gaps appear as unknown.
- **Daily reports** split at local midnight. Select a date or an app to see sessions, totals and trends. The dashboard includes light and dark themes and optional English and Hindi tooltips.

<details>
<summary>Dark theme preview with sample data</summary>

![ScreenTree in dark mode](docs/dark.png)

</details>

## Build on Windows x64

Install Visual Studio Build Tools with MSVC for x64, Roslyn, the Windows SDK including C++/WinRT, and .NET Framework 4.x with WPF. Run these commands in Command Prompt from the source folder.

~~~bat
build.cmd
build.cmd test
~~~

Run `dist\ScreenTree.exe` and keep the contents of `dist` together. To create a per-user installer, run `build.cmd package` and then open `ScreenTree-Setup.exe`. The optional browser extension tests use `node tests\extension.cjs`.

## Privacy and accuracy

Use ScreenTree on your own Windows account. History is stored in `%LOCALAPPDATA%\ScreenTree\history.db`. The optional browser extension reports the focused site's hostname to the local recorder. Website time is included in browser time. You can pause recording, exclude apps and clear history in the dashboard. Keep exported reports and backups private.

Foreground focus and media sessions are estimates of attention. Playback detection works at the app level and depends on what Windows reports. A sudden power loss can leave a gap since the last checkpoint.

## Credits and license

ScreenTree, its interface and the Iris icon are by **Ranjan Vishwakarma**. Copyright © 2026 Ranjan Vishwakarma.

The [MIT License](LICENSE) permits personal and commercial use, modification and redistribution. Include the copyright and permission notice with copies or substantial portions of the software.
