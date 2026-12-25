# Blackhole Island

A free Windows 11 desktop preview that puts notifications, volume, screen brightness and video controls in a small, customizable bar above your windows. Your wallpaper stays unchanged.

**[Download 1.0.21 for Windows 11](https://github.com/kinanissa/blackholehompage1.0/raw/refs/heads/main/BlackholeIsland-1.0.21.msix)** · [PDF setup guide](Blackhole-Island-Guide.pdf) · [Changelog](CHANGELOG.md) · [C# source](Island.cs)

> **Unsigned preview.** Installation requires administrator approval and can affect all users. Windows cannot verify the publisher. Review the source and the [checksum](SHA256SUMS.txt) before installing. Use a PC you manage. There is no need to turn off security protections or install a certificate.

## Get started

1. Download the MSIX and [read the installation steps](Blackhole-Island-Guide.pdf). In PowerShell, run `Get-FileHash .\BlackholeIsland-1.0.21.msix -Algorithm SHA256` in the download folder. Compare the result with SHA256SUMS.txt.
2. If you trust the build, open Windows PowerShell as administrator in the same folder and run `Add-AppxPackage -Path .\BlackholeIsland-1.0.21.msix -AllowUnsigned`. [Microsoft's unsigned package instructions](https://learn.microsoft.com/en-us/windows/msix/package/unsigned-package) explain why double-click installation can fail.
3. Launch **Blackhole Island Preview** from Start. Click the pill to expand and select **Settings**. Alerts are optional.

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
