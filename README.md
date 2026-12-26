# Blackhole Island

`Windows 11`  `v1.0.37`  `Free`  `Unsigned preview`

Keep a countdown above your windows, scroll to adjust volume and launch pinned apps from a dock on any screen. Your wallpaper stays the same.

**[Download for Windows 11 ↓](https://github.com/kinanissa/blackholehompage1.0/releases/download/v1.0.37/BlackholeIsland-1.0.37.msix)** · [Release notes](https://github.com/kinanissa/blackholehompage1.0/releases/tag/v1.0.37) · [Read the C# source](Island.cs) · [Setup guide](Blackhole-Island-Guide.pdf) · [Checksums](SHA256SUMS.txt) · [Changelog](CHANGELOG.md)

> [!IMPORTANT]
> Windows cannot verify the publisher of this unsigned preview. Installation requires administrator approval and can affect all users. Review the source and setup guide first. A matching checksum confirms the file matches the published copy. It cannot establish that the app is safe.

![Windows desktop with the compact Island at the top and Blackhole Dock at the bottom](docs/desktop.png)

## Try these controls

| Task | How |
| --- | --- |
| Keep a timer visible | Start a Windows Clock timer. Once it appears in the Island, minimize Clock. |
| Adjust sound | Scroll over the Island. |
| Change brightness | Hold Shift and scroll on a supported laptop. |
| Pin an app or site | Right-click the dock. Drag icons to reorder them. |
| Switch networks | Click Wi-Fi beside the clock and select a network. |

## Before installing

Use a Windows 11 PC you manage. Notification access is optional. You can [build from source](#build-from-source) on 64-bit Windows 11.

## Get started

1. Download the MSIX and [read the installation steps](Blackhole-Island-Guide.pdf). In PowerShell, run `Get-FileHash .\BlackholeIsland-1.0.37.msix -Algorithm SHA256` in the download folder. Compare the result with SHA256SUMS.txt.
2. If you trust the build, open Windows PowerShell as administrator in the same folder and run `Add-AppxPackage -Path .\BlackholeIsland-1.0.37.msix -AllowUnsigned`. [Microsoft's unsigned package instructions](https://learn.microsoft.com/en-us/windows/msix/package/unsigned-package) explain why double-click installation can fail.
3. Launch **Blackhole Island Preview** from Start. Click the pill to expand and select **Settings**. Alerts are optional.

## What's new in 1.0.37

![Illustration of the countdown in the Island](docs/island.svg)

**Timers stay visible when you minimize Windows Clock.** Wait until the timer appears on the Island before minimizing. The Island counts down from the last reading and resyncs when you restore the timer view. Windows Clock handles the alarm.

## Display and activity features

- **See what's running.** Open and minimized apps get an underline. The line and the full-screen dock reveal bar match your Island accent.
- **Follow Windows Clock.** The Island widens for visible timers between the time and battery. Paused timers get a pause mark. Stopwatch and Focus detection depend on what Windows Clock exposes.
- **Use multiple monitors.** Each connected screen gets a clickable Island and dock with shared settings. This update includes fixes for mixed display scaling and secondary taskbars.
- **Start at sign-in.** See [optional startup instructions](CHANGELOG.md#optional-launch-at-sign-in) to add a Windows shortcut.

## Using the dock

**Blackhole Dock** brings your pinned apps and five most recently used apps to the bottom of your desktop. Open **Island → Settings → Blackhole Dock** to show or hide it.

- **Make it yours.** Right-click the dock to pin an app or website. Drag icons to reorder them, drag upward to remove them, and drag the divider vertically to resize. Right-click a recent app to keep it in the dock.
- **Choose how pins work.** Include Windows pins adds taskbar apps alongside yours. Follow Windows taskbar mirrors their order. Turn both off for a fully manual layout.
- **Keep the bottom edge clear.** With the dock visible, switch on **Hide taskbars on all screens** in Island Settings. This experimental setting applies to all connected taskbars for this session. Switch it off or exit the Island to restore the taskbar.
- **Change networks.** Click the Wi-Fi icon beside the clock, select a network and click Connect. Windows may request location permission for scanning.
- **Control your history.** Recent app IDs stay on your PC. Turn off Show recent apps in the dock menu to clear them.

**More to come.** Custom icons are still being drawn. For now the dock uses available Windows app icons and fallback artwork. You can try your own PNGs in the Icons folder beside the app preferences. Match each filename to its app name and restart the Island.

[All changes since 1.0.21](CHANGELOG.md)

[Read the v1.0.37 guide](Blackhole-Island-Guide.pdf) for installation (page 1), alerts (page 2), sound and brightness (page 3), dock settings (page 4), and Clock, Wi-Fi and startup (page 5).

## Using the island

- **Notifications** — Enable alerts in the island. In Windows Settings > System > Notifications, select a sender, disable **Show notification banners** and keep Notification Center enabled. Alternatively use Do not disturb, which allows priority exceptions.
- **Volume** — In island Settings, switch **Volume keys** from Windows to Island. The selection now survives restarts. If you see **Island unavailable**, the app will retry on the next launch. Scroll over the pill if your keyboard reserves these keys. Some hardware still shows a separate popup.
- **Brightness** — Hold Shift and scroll over the island or press Ctrl + Alt + Page Up / Page Down to adjust supported laptop screens in five-point steps. Settings > Brightness remembers your mode. Fn keys may still show the Windows popup.
- **Opening alerts** — Click to open a sender. Shift-click to choose another app or website. A saved title may match unrelated alerts. Site links can open a homepage. Edge tab matching is best effort and may open duplicates.
- **Exit** — Expand the island and click Exit. Uninstall through Windows Settings > Apps > Installed apps. Restore Windows banners separately if you disabled them.

## Privacy and limitations

This full-trust desktop app can read notification text when you grant permission. Hide previews with the **Notification text** setting or turn alerts off. Revoke access in Windows privacy settings. App choices and preferences stay on the PC under `%LOCALAPPDATA%\BlackholeHompage1.0` or its packaged equivalent. Opening a web alert checks Edge tab titles and addresses locally. Only click alerts from senders you trust.

Windows Clock detection is experimental. Media controls require a video session that Windows can identify. This project was vibe coded with ChatGPT and Codex.

## FAQ

**Why are video controls missing on YouTube?** Windows must expose a video session the Island can identify. Some browser sessions do not show controls.

**Can I keep the Windows taskbar?** Yes. Leave **Hide taskbars on all screens** off. You can also turn off Blackhole Dock independently.

**How do I remove the preview?** Expand the Island, choose **Exit**, then uninstall Blackhole Island Preview from **Settings → Apps → Installed apps**.

## Build from source

Use 64-bit Windows 11 with the built-in .NET Framework compiler and Windows PowerShell. Download the repository ZIP, extract it, review [Build.ps1](Build.ps1) and run `.\Build.ps1` from the project folder if permitted by your device policy. The script compiles [Island.cs](Island.cs), generates the icons and manifest, then writes an unsigned MSIX to `outputs`. It does not install the app. Local build checksums can differ.

[Report an issue](https://github.com/kinanissa/blackholehompage1.0/issues) · Never include private notification text or personal settings in a report.


