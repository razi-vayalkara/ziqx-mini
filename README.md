# Ziqx Mini

An unofficial always-on-top Workforce timer for x64 Windows. The app displays your time worked and opens Attendance. It never checks you out.

## Run

Save `ZiqxMini.exe` in a permanent folder and open it. The compact executable requires the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and the [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). No separate DLLs or open browser are required.

Sign in to Workforce. The sign-in window hides after the first valid timer reading. Drag the six dots to move the widget and click the time to open Attendance. The subtitle alternates every five seconds between your selected daily goal and a local finish estimate while the timer advances. The estimate assumes you keep working without a break.

At your goal, the subtitle shows **Goal completed**. After one full extra minute, it alternates every five seconds with your overtime. Once Workforce confirms checkout, **Done for today** takes priority, even if you finished early. Closing Attendance requests a background refresh. A stopped timer alone never counts as checkout.

Click × to hide the widget in the system tray. Click the tray icon or press **Ctrl+Shift+Z** to show or hide it. Opening the app again brings back the existing widget. Right-click the tray icon to open Settings, view Attendance, or **Quit Ziqx Mini**.

In Settings, choose **My work hours** to set the daily goal to **Employee (8 hours)** or **Intern (4 hours)**. The choice is saved locally and only affects the widget. Employee is the default.

Use the gear to change opacity (30–100%), toggle edge snapping, or enable compact mode. Compact mode hides the subtitle and close button when Settings is closed. Drag within 12 logical pixels of a work area edge to snap into place with an 8-pixel inset at standard scaling. Click the circular arrow beside Settings to sync immediately. It turns amber when offline or when a sync is delayed. Settings shows the time of the last successful Workforce refresh. If you move the EXE, turn **Start with Windows** off and on again to update its shortcut.

Sign-in and position stay on each user's computer in `%LOCALAPPDATA%\ZiqxMini`. Existing installations reuse `%LOCALAPPDATA%\ZiqxTimer`.

The local timer advances once per second. Between syncs the widget suspends the hidden Workforce page when possible. It keeps reading live seconds near and beyond the goal and watches the open Attendance window for changes. It refreshes in the background every minute (every 15 seconds before check-in and during breaks), on wake or unlock, and when connectivity returns. The sync arrow spins while refreshing. During active work, a local clock keeps ticking through refreshes and brief outages for up to 90 seconds after the last advancing reading. It stops on a reported break or checkout. The timeline helps detect session changes and recorded breaks, while the seconds timer supplies the exact total. Only Workforce readings count toward the goal. The widget retries every 30 seconds while online and shows a warning after one minute without a reading. It leaves the visible sign-in and Attendance windows alone.

## Updates

Ziqx Mini checks GitHub for the latest published stable release at startup. A green dot on the gear means an update is available. Open Settings to check again or choose **Update and restart**. The app verifies the download size, GitHub SHA-256 checksum and file version before replacing the running EXE. Your sign-in, preferences and saved position stay in place.

Updates require write access to the app folder. If you have multiple copies, update the one you use for startup. Versions released before the updater was added need one manual upgrade.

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
