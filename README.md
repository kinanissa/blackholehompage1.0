# Blackhole Island

A free Windows 11 desktop preview that puts notifications, Wi-Fi, volume, screen brightness and video controls in a small, customizable bar above your windows. Your wallpaper stays unchanged.

**[Download 1.0.37 for Windows 11](https://github.com/kinanissa/blackholehompage1.0/raw/refs/heads/main/BlackholeIsland-1.0.37.msix)** · [PDF setup guide](Blackhole-Island-Guide.pdf) · [Changelog](CHANGELOG.md) · [Linear](https://linear.app/kinan-issa/document/windows-island-changelog-prototype-through-1037-d91d1c68d4c0) · [C# source](Island.cs)

> **Unsigned preview.** Installation requires administrator approval and can affect all users. Windows cannot verify the publisher. Review the source and the [checksum](SHA256SUMS.txt) before installing. Use a PC you manage. There is no need to turn off security protections or install a certificate.

## Get started

1. Download the MSIX and [read the installation steps](Blackhole-Island-Guide.pdf). In PowerShell, run `Get-FileHash .\BlackholeIsland-1.0.37.msix -Algorithm SHA256` in the download folder. Compare the result with SHA256SUMS.txt.
2. If you trust the build, open Windows PowerShell as administrator in the same folder and run `Add-AppxPackage -Path .\BlackholeIsland-1.0.37.msix -AllowUnsigned`. [Microsoft's unsigned package instructions](https://learn.microsoft.com/en-us/windows/msix/package/unsigned-package) explain why double-click installation can fail.
3. Launch **Blackhole Island Preview** from Start. Click the pill to expand and select **Settings**. Alerts are optional.

## What's new in 1.0.37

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

[All changes since 1.0.21](CHANGELOG.md) · [Linear project changelog](https://linear.app/kinan-issa/document/windows-island-changelog-prototype-through-1037-d91d1c68d4c0) (workspace access may be required)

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

## Build from source

Use 64-bit Windows 11 with the built-in .NET Framework compiler and Windows PowerShell. Download the repository ZIP, extract it, review [Build.ps1](Build.ps1) and run `.\Build.ps1` from the project folder if permitted by your device policy. The script compiles [Island.cs](Island.cs), generates the icons and manifest, then writes an unsigned MSIX to `outputs`. It does not install the app. Local build checksums can differ.

[Report an issue](https://github.com/kinanissa/blackholehompage1.0/issues) · Never include private notification text or personal settings in a report.


