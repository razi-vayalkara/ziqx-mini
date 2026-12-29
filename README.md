# Ziqx Mini

An unofficial always-on-top Workforce timer for x64 Windows. The app displays your time worked and opens Attendance. It never checks you out.

## Run

Save `ZiqxMini.exe` in a permanent folder and open it. The single executable includes .NET and the WebView2 loader. Windows needs the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). No separate DLLs or open browser are required.

Sign in to Workforce. The sign-in window hides after the first valid timer reading. Drag the six dots to move the widget, click the time to open Attendance, and click × to quit. The gear opens **Start with Windows**. If you move the EXE, turn startup off and on again to update its shortcut.

Sign-in and position stay on each user's computer in `%LOCALAPPDATA%\ZiqxMini`. Existing installations reuse `%LOCALAPPDATA%\ZiqxTimer`.

## Build and release

Run `./desktop/build.ps1` in PowerShell on Windows with the .NET 10 SDK. Share only `dist\ZiqxMini.exe`. The app is unsigned.

GitHub Actions builds the app on pushes to main, pull requests, and manual runs. The workflow tests startup with a temporary profile and uploads a build artifact. Pushing a version tag such as `v1.0.0` also publishes the tested EXE to GitHub Releases.

The icon comes from the [Ziqx logo](https://ziqx.cc/images/logo.svg). Ziqx Mini is an independent project.
