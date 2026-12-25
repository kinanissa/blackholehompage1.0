# Blackhole Island changelog

[Setup guide](Blackhole-Island-Guide.pdf) · [Download the Windows preview](BlackholeIsland-1.0.37.msix)

[Linear changelog](https://linear.app/kinan-issa/document/windows-island-changelog-prototype-through-1037-d91d1c68d4c0)

## 1.0.37 — Keep timers visible when Clock is minimized

Start a timer in Windows Clock and wait for it to appear on the Island. You can then minimize Clock. The Island counts down from the last reading, keeps paused timers steady and removes finished timers. Restore the timer view to sync any changes. Windows Clock still handles the alarm.

Tested countdown, pause, reset, expiry and hour rollover with simulated readings and a minimized test window. Live behavior can vary with the Windows Clock version.

## 1.0.36 — See which apps are open

A short line under a dock icon means the app has an open window, even if it's minimized. Close the last window and the line disappears. The line and the small dock reveal bar at the bottom of a full-screen or maximized app use the Island accent you choose in Settings. Window matching can miss some apps and browser shortcuts.

## 1.0.35 — Windows Clock in the Island

Start a timer in Windows Clock. The Island widens to show the activity between the time and battery, then shrinks when the activity ends. It can display several visible timers and mark paused ones. Stopwatch and Focus detection are experimental. The Island reads controls exposed by Windows Clock, so switching Clock views or using a different language can affect detection.

## 1.0.34 — Hide taskbars on all screens

Open Island Settings with the dock visible and enable **Hide taskbars on all screens**. This also covers secondary monitors. Turn it off, hide the dock or exit the Island to restore the taskbars. The switch resets at the next launch.

## 1.0.33 — Mixed display scaling

Fixed a positioning issue that could put the second dock below the visible desktop when monitors used different scaling. The Island and dock were checked on two displays.

## 1.0.32 — One Island and dock per display

One running app now shows the Island and dock on each connected screen. Both displays share pins, recent apps and preferences. You can use the controls from either screen. The layout adjusts when displays connect or disconnect.

### Optional launch at sign-in

Windows handles startup separately. Press **Win + R**, enter `shell:AppsFolder`, and locate **Blackhole Island Preview**. Open `shell:startup` the same way, then drag the app into that folder to create a shortcut. Remove the shortcut to stop automatic launch. Installing this preview leaves startup optional.

**More to come.** The custom icon set is still in progress.

## 1.0.31 — Keep the Windows taskbar out of the way

With Blackhole Dock visible, open **Island → Settings → Hide Windows taskbar**. This optional switch targets the primary taskbar so moving the pointer to the screen edge won't bring it over the dock. Switch it off, hide the dock, or exit the Island to restore it. It resets on restart. A helper watches for unexpected exits. Restore behavior was tested on a sample window. Live behavior may vary by Windows build.

## 1.0.30 — Less background work

The Island checks video playback while the controls are visible, reuses animation frames, and clears unused icons. Short tests showed lower memory usage after restart. CPU results varied.

## 1.0.29 — Wi-Fi menu redesign

Signal bars replace technical readings. The menu now uses the Island's dark background, rounded buttons, and a small checkmark in your chosen accent color.

## 1.0.28 — Wi-Fi beside the clock and automatic pin imports

* Click the Wi-Fi icon beside the clock to open the connection menu.
* **Include Windows pins** adds Windows taskbar apps to your custom dock. **Follow Windows taskbar** mirrors the Windows pin order instead. Turn mirroring off to arrange apps yourself.
* Recent app IDs are saved locally so closing an app or restarting the Island keeps it in the list. Turn off **Show recent apps** to clear the list.

## 1.0.27 — Resize the dock and switch Wi-Fi networks

* Drag the divider up or down to resize the dock. Your size is saved.
* Recents now holds five distinct apps. Reusing one moves it to the front. A sixth replaces the oldest.
* Check the current network, refresh nearby networks, choose one and click **Connect**. Enter a password if needed. Windows may require location permission to scan. Live switching hasn't been verified on every adapter.

## 1.0.26 — Drag feedback

Icons lift and follow the pointer. Drag upward until the red minus appears, then release to remove an item from that section. Drag back before releasing to cancel removal. Pinned apps can also appear in Recents.

## 1.0.25 — More room for apps

Restored the default app lineup and moved **All apps** from the black hole button into the dock's right-click menu.

## 1.0.24 — Recent apps and custom layouts

A divider separates pinned apps from recently used ones. Drag apps to reorder them. Drag a recent app into the pinned section or right-click it and choose **Keep in Dock**.

## 1.0.23 — Windows icons and taskbar mirroring

The dock uses installed app icons where available. Right-click to pin apps or websites or follow Windows pins. Custom PNGs can override app icons by name.

## 1.0.22 — Blackhole Dock

Added a floating desktop dock with hover magnification, launch animations and an option to tuck away under maximized windows. Move the pointer to the lower edge to reveal it. Toggle the dock from Island Settings.

**More to come.** The custom icon set is still being drawn. This preview uses the icons already on your PC and fallback artwork where needed.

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



