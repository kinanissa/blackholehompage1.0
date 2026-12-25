# Blackhole Island changelog

[Setup guide](Blackhole-Island-Guide.pdf) · [Download the Windows preview](BlackholeIsland-1.0.21.msix)

## 1.0.21 — Screen brightness controls

* The island shows the brightness percentage when a supported built-in display changes.
* Hold **Shift** and scroll over the island, or press **Ctrl + Alt + Page Up** or **Page Down** to adjust brightness in five-point steps.
* Choose **Settings > Brightness** to switch between Island and Windows. The app remembers this choice separately from volume keys.
* Tested a change from 100% to 95% and back to 100% on one laptop. Display support varies. Hardware Fn keys may still show the Windows popup.

## 1.0.20 — Volume keys remember your choice

* Choose Island or Windows under Settings > Volume keys. The app saves your selection immediately and restores it on launch. When upgrading from 1.0.19, choose Island once if the switch still shows Windows.
* If another app has the keys, the island shows “Island unavailable” and tries again on the next launch. Scrolling over the island still adjusts volume.
* Tested both saved preferences with temporary settings. Confirmed Island mode stayed selected after closing and reopening the installed app.

## 1.0.19 — Reuse Edge tabs
Web alerts check existing Microsoft Edge windows before opening the site. The island uses available addresses and recognizable tab titles. If it cannot confirm a match, it opens the website normally. A read-only test found WhatsApp Web. Live switching still needs broader testing.

## 1.0.18 — Remembered ChatGPT destinations
Improved ChatGPT recognition and lookup of saved notification titles. A live test opened ChatGPT directly without repeating the app picker.

## 1.0.17 — Website choices
Added WhatsApp Web and manual domain entry to the picker. Saved web choices open over HTTPS. Sites may open at their homepage when a conversation link is missing.

## 1.0.16 — Remember by title
Added title-based choices for missing sender details and improved website domain detection. Two alerts with the same title can share a saved choice.

## 1.0.15 — App picker
Added matching by app ID, package family and display name. Shift-click to change the destination.

## 1.0.14 — App activation
Added Windows application activation and a fallback for ChatGPT. Some sender identities still required manual selection.

## 1.0.13 — Direct clicks
Removed action labels and the automatic Notification Center redirect. Click the message to open its sender. Use × to hide it.

## 1.0.12 — Sender links
Introduced direct app launches and a fallback to Windows notifications for web alerts. Added checks for alerts changing during a click.

## 1.0.11 — Alert controls
Added Notification Center and Hide controls, later simplified in 1.0.13. Increased preview time to 12 seconds. Hover to keep the alert visible.

## 1.0.10 — Volume and idle performance
Fixed a crash when setting system volume and added fallback to Windows keys. Reduced idle checks. One test PC showed a working set change from about 69 to 48 MiB. Memory use varies.

## 1.0.9 — Message previews
Added the sender, title, message and a setting to hide preview text.

## 1.0.8 — Windows integration
Moved to unsigned MSIX packaging for the permission-based notification listener. Added wheel volume control and optional keyboard handling.

## Earlier prototypes
- Tested a simulated animated wallpaper, then preserved the existing Windows background by default and added a Personalization shortcut.
- Added rounded controls, colors, position, opacity, time format, battery and always-on-top preferences.
- Limited playback controls to identified active videos.
- Replaced the built-in timer with experimental Windows Clock detection, volume indicators and Windows notifications.

