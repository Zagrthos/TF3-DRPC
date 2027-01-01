---
title: Windows and macOS parity
type: reference
summary: What differs between Windows and the Mac, and what holds for each difference.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Platforms/**, companion/Tf3Drpc.App/CompanionApplication.xaml, companion/Tf3Drpc.App/Views/Settings/SettingsWindow.xaml, companion/Tf3Drpc.Core/Services/Discord/DiscordConnector.cs]
last_reviewed: 2026-12-28
status: current
---

# Windows and macOS parity

What the companion app does differently on Windows and macOS, and what holds for each difference.
It is based on the code of both platforms ([Platforms/Windows/](../../companion/Tf3Drpc.App/Platforms/Windows/), [Platforms/MacCatalyst/](../../companion/Tf3Drpc.App/Platforms/MacCatalyst/), the `OnPlatform` resources and the platform checks in Core).
The platform design itself is in [companion app platform](companion/025-platform.md).
Last checked on Windows on 2026-12-24 with build 40464 of the game and on the Mac on 2026-10-24 with build 40425 of the game.

Windows compiles the Mac code but cannot link, publish or run it, so a change to it is checked on a Mac.
A pull request that changes Mac code from Windows says that it did not run there.
Every difference in the [summary](#summary) is done or checked on a Mac (macOS 27, the Native AOT publish), unless its entry says otherwise.
The data folder in the Library, the take-over of the old folder and "Open Data Folder" were not checked on a Mac yet.

## Summary

| Feature | Windows | macOS | Verdict |
|---|---|---|---|
| Game build in the settings window | Read from `Starting up build version: <number>` in the game log | The same line in `stdout.txt`; the window showed "Transport Fever 3 · Build 40425" | **Checked** |
| Preset tooltips | Hovering an entry of "Status appearance" shows what the preset would put on Discord | The same, as the entry's tooltip in the pop-up menu | **Done** ([preset tooltips](#preset-tooltips)) |
| Minimum window size 400 × 500 | Enforced by the XAML | Holds as well | **Checked**, nothing to fix ([minimum window size](#minimum-window-size)) |
| Cmd+W | No equivalent | Only hides the window, like the close button | **Checked**, nothing to fix ([Cmd+W](#cmdw)) |
| Theme setting | Checked: light, dark and "Same as the system" switch the window at once, also at start | The same; the native title bar needed the window's appearance | **Fixed and checked** ([theme setting](#theme-setting)) |
| Game process and its path | A search by name (`Process.GetProcessesByName`, `MainModule` for the path), taking the first process of the current user; while the game runs, a lookup by process ID and start time (`Process.TryGetProcessById`) | Same code (`GameProcessService`); the owner check is `proc_pidinfo` against `geteuid()` instead of the process token | **Search by name checked** on both platforms with the end-to-end test; **lookup by process ID checked** on Windows with the game, unchecked on macOS; **owner check** checked on Windows with the game, unit-proved on macOS with a scratch program (own process yes, `launchd` no) and unchecked there with the game ([status](015-status.md#known-limits)) |
| Discord connection | Named pipe of the current user (`PipeOptions.CurrentUserOnly`) | Unix socket of the current user in `$TMPDIR`, through the same pipe client | **Checked** with the end-to-end test before the owner check; with it, checked with the real Discord, on Windows with the app and on macOS with the live test only ([status](015-status.md#known-limits)) |
| Click on the tray icon | Double-click opens the settings, right-click the menu | A click opens the menu, with Settings… in it | Keep: each follows its platform |
| Mouse wheel over a closed picker | Scrolls the page instead of changing the setting | The pop-up button ignores the wheel | Keep: nothing to fix on macOS |
| Window look | Mica or Acrylic, MAUI title bar with icon and version | Native title bar with the version as subtitle, grouped boxes | Keep: each looks native |
| More contrast | A contrast theme: the page's own colours become the ones that the user chose | "Increase contrast": the page shows the program's own set with at least 7:1 | Keep: the Mac has no colours of the user to take. Not seen on either system yet (2026-12-28) |
| Announcement of a warning | Given to the screen reader when the window shows it | The same, but only while VoiceOver runs | Keep: MAUI does it so. Not checked on a Mac yet (2026-12-28) |
| An exception in an entry of the tray menu | Logged, and the app goes on | Logged, and the app ends | Keep, not tried on a Mac ([kept different](#kept-different)) |
| Cmd+Q, App Translocation, Gatekeeper | Not applicable | macOS only | Keep |
| Data folder | `DATA` beside the program | `~/Library/Application Support/com.zagrthos.tf3drpc/`, which takes over an old `DATA` folder beside the `.app` | Keep: a downloaded Mac app can run from a place where it cannot write ([portable operation](companion/045-portable-operation.md#where-the-data-folder-is)) |
| Menu item that opens the data folder | None, because the folder is beside the program | "Open Data Folder" in the menu bar menu | Keep: Finder hides the Library |

## The same on both

- **Tray / menu bar:** the same menu but for "Open Data Folder" on the Mac (Language with "Same as the game" and the 13 languages, checkmarks, Settings…, Exit), texts that follow the language at once, the tooltip "TF3-DRPC", and the settings window shown at start when the icon can't be created.
- **Settings window:** start size 520 × 780, centred on the primary display (on macOS the one with the menu bar, also when another app on a second display is active), closing only hides it, the header's 240 height limit, the accessible names, headings and announcements, the switch of the store button, light and dark theme, the warnings (data folder, log file), Exit.
- **Single instance:** a second start exits and the running app shows its settings window (on the desktop macOS may leave it behind the active app, over the full-screen game it comes to the front; see [single instance](companion/055-single-instance.md)).
- **Exit:** the tray, the window's Exit and Cmd+Q all go through `IAppLifecycleService`, so a pending template edit is saved.
- **Paths and data:** `settings.json` and `logs/` in the data folder, the Steam account choice, `profile.lua`, the `.mo` translations, the game folder (from Steam's `libraryfolders.vdf`, never from the process path alone), the file log with 7 days of retention.
- **Core:** the only platform check is the Discord transport in `DiscordConnector`.

## Preset tooltips

**Done.**
On Windows, `WindowsPickerHandler` attaches a tooltip to each entry of the preset picker and asks the item for its text (`IDescribedOption.Description`) when the tooltip opens, so it shows the current values.
`MacPickerHandler` does the same for the native pop-up button's menu:

- Each menu action's `DiscoverabilityTitle` is the item's description when the item is an `IDescribedOption`; Mac Catalyst shows it as the entry's tooltip, also in a pop-up button's menu.
- The menu is built again each time it opens (`UIControlEvent.MenuActionTriggered`), not only when the picker's items change, so the values are as current as on Windows and nothing new is read.
- The selection behaviour of the pop-up button (`ChangesSelectionAsPrimaryAction`) and the check mark on the selected entry stay.

On the Mac, with the game running, the tooltip appears beside the entry.
It follows the in-game month without any other change to the picker (in French "janvier 1900", then "février 1900" after the month changed).
"Alternating" shows its three layouts separated by a blank line.
Choosing an entry still changes the preset and moves the check mark.
The theme and language pickers, which have no descriptions, work as before.

## Minimum window size

**Checked, nothing to fix.**
The minimum of 400 × 500 is set only as `MinimumWidth` and `MinimumHeight` in [Views/SettingsWindow.xaml](../../companion/Tf3Drpc.App/Views/Settings/SettingsWindow.xaml), and Mac Catalyst passes it on: asked for 300 × 300, the window becomes 400 × 500.
The minimum-window check of [other checks](../500-operations/015-manual-test.md#other-checks) passes on macOS too, with the theme picker: the preview lines end in "…" after two lines and the pickers and Exit stay visible.

## Cmd+W

**Checked, nothing to fix.**
Cmd+W in the settings window goes the way of the close button, which `MacWindowService` points at an action that only hides the window: the app keeps running, and "Settings…" and a second start show the same window again (its AppKit window number stays the same), with the close button still only hiding it.

## Theme setting

**Fixed and checked.**
The theme reaches the page and the native controls through `Application.UserAppTheme`, and `MacWindowService` gives the AppKit window the Aqua or DarkAqua appearance for its title bar, as described under [theme](companion/065-settings-window.md#theme).
On the Mac, "Light mode" and "Dark mode" switch the page, the pop-up buttons and the title bar at once, also against the opposite system setting.
A saved "Light mode" applies at start; with "Same as the system" the window follows when macOS switches between light and dark.

## Checked by the end-to-end test

The macOS end-to-end test confirmed:

- `Process.GetProcessesByName("TransportFever3")` finds the game from the Mac Catalyst app, and `MainModule` gives its path: the app log has the start with the executable (`…/steamapps/common/Transport Fever 3/TransportFever3`) and the end of the game process.
  The test ran before the app looked up a running game by its process ID, so it covers the search by name only.
- The presence reaches Discord over the Unix socket, and Discord accepts it.

## Kept different

- **Click on the tray icon:** a Windows tray icon opens its window on a double-click; a macOS menu bar icon opens its menu on a click, and the settings are one entry away.
  Adding a double-click on macOS would go against the platform.
- **Mouse wheel over a picker:** WinUI's combo box changes the selection with the wheel, so `WindowsPickerHandler` stops that; macOS's pop-up button doesn't, so there is nothing to match.
- **Window look:** Mica or Acrylic and the MAUI title bar on Windows; the native title bar, grouped boxes and native controls on macOS (`MacPage`, `MacGroup`, `MacField`, `MacPickerHandler`, `MacSwitchHandler`).
  Both are meant to look native.
- **Exception that nobody caught:** WinUI lets the app mark it as handled, so the app goes on after one in an entry of the tray menu ([every place](companion/015-architecture.md)).
  The Mac code does nothing of the kind, so the app logs it and ends.
- **macOS only:** Cmd+Q through the exit steps, the take-over of the old `DATA` folder, "Open Data Folder", a Dock icon only while the window is open (`LSUIElement`), no App Sandbox.
- **Windows only:** hiding the window from Alt+Tab while it's hidden; on the Mac the app is in the app switcher only while the window is open.
