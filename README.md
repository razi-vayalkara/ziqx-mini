# Ziqx Mini

An unofficial always-on-top Workforce timer for x64 Windows. The app displays your time worked and opens Attendance. It never checks you out.

## Run

Save `ZiqxMini.exe` in a permanent folder and open it. The compact executable requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). No separate DLLs or open browser are required.

Sign in to Workforce. The sign-in window hides after the first valid timer reading. Drag the six dots to move the widget, click the time to open Attendance, and click × to quit. The gear opens **Start with Windows**. If you move the EXE, turn startup off and on again to update its shortcut.

Sign-in and position stay on each user's computer in `%LOCALAPPDATA%\ZiqxMini`. Existing installations reuse `%LOCALAPPDATA%\ZiqxTimer`.

## Uninstall

Close any other running copies. Open Settings, choose **Uninstall Ziqx Mini**, and review the paths before confirming. This removes the running EXE, any identical copy targeted by the startup shortcut, both current and legacy local profiles, and the startup shortcuts. It leaves your Workforce account, attendance records, shared runtimes, and unrelated files intact. Separately downloaded copies must be removed individually.

## Build and release

Run `./desktop/build.ps1` in PowerShell on Windows with the .NET 10 SDK. Share only `dist\ZiqxMini.exe`. For a larger single EXE with .NET included, use `./desktop/build.ps1 -IncludeRuntime`. Both builds need WebView2. The app is unsigned.

Pushes to `main` and pull requests build and test the compact EXE without creating a release.

1. Open [Build and promote Ziqx Mini](https://github.com/razi-vayalkara/ziqx-mini/actions/workflows/windows.yml) and choose **Run workflow**.
2. Select `main` and enter an unused version such as `v1.0.0`.
3. After the startup test passes, the workflow creates or fast-forwards `release` to the tested commit and attaches the same EXE to a draft with generated notes.
4. Review the draft under **Releases** and select **Publish release** when ready.

If main changes during the build, start a fresh run. The workflow never force-pushes the release branch.

The icon comes from the [Ziqx logo](https://ziqx.cc/images/logo.svg). Ziqx Mini is an independent project.
