# Changelog

All notable changes to this project are documented in this file.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
The companion app and the mod are released together.
A version's number is that of the app, which is on GitHub, while the mod's revision is on mod.io.
The section of a version is also the text of its GitHub release and of the Mod Hub upload, which [New-ReleaseText.ps1](tools/New-ReleaseText.ps1) prints in the form that both take.

## [Unreleased]

- On Windows the app keeps running when an entry of its tray menu fails, and writes the error to its log.
- The app also keeps running when an update of its window or its menu fails, and writes the error to its log.
- The app's log names the place in the code where an error happened, which makes a report easier to follow.
- A power cut while the app saves no longer leaves an empty settings file.
- On the Mac the app keeps its settings and logs in `~/Library/Application Support/com.zagrthos.tf3drpc`, and no longer in a `DATA` folder beside the app.
- On the Mac, when you update, move the new app with Finder to where the old one was.
  At its first start it takes over the old `DATA` folder and deletes it afterwards.
- On the Mac the menu bar menu has "Open Data Folder", which shows that folder in Finder.
- "Show a button to the Steam store" is now a switch instead of a check box.
- The title bar of the settings window on Windows is lower, and the section titles are semibold.
- The settings window takes the colours of a Windows contrast theme, also when you switch the theme while the app runs.
- On the Mac, the settings window uses stronger colours while "Increase contrast" is on.
- On the Mac the border of the template fields is easier to see.
- The red of the warnings in the settings window is easier to read, in light and in dark mode.
- A screen reader reads a warning of the settings window when it appears, and can jump between the section titles.
- On the Mac the system's own menus and dialogues of the app are in your language.
- On the Mac the app is in the Dock and in Cmd+Tab while its settings window is open, so you find the window again behind other apps.

## [0.1.1] - 2026-12-24

An update of the companion app.
The mod stays at revision 1 and needs no update.

- The app and the mod work with Transport Fever 3's Update 1 (build 40464), checked on Windows.
  Neither needed a change for it.
- The app runs on the final release of .NET 11 instead of a release candidate.
- The app talks only to a Discord that runs under your own user account, and finds Discord even when an unresponsive program holds its first connection.
- A savegame name is shown as one plain line: line breaks, control characters and characters that turn the text around are left out.
- A day's log takes up no more than about 10 MB.
- The app no longer starts through "Run as administrator": it needs no administrator rights, and started that way it can't reach Discord.
  It tells you so and closes.
- The app recognises the game only when it runs under your own account, and finds the game's files through Steam's list of library folders, so a game in another library is found as well.
- The app's log shows your home folder as `~` and your Steam account folder as `<steam-account>`.
- `THIRD-PARTY-NOTICES.txt` gives the licence of every package in the app.
  Some packages were listed without their own licence, or only with a link to it.

**Good to know**

- The app isn't code-signed yet.
  Windows shows a SmartScreen warning, and macOS blocks the first start.
  The [README](https://github.com/Zagrthos/TF3-DRPC#3-get-the-companion-app) explains what to do.
- The Windows app needs a processor with the x86-64-v2 instruction sets; the [README](https://github.com/Zagrthos/TF3-DRPC#requirements) lists the requirements.
- The macOS app is experimental and needs a Mac with Apple silicon and macOS 26 or later.
  This version wasn't tested with the game on macOS; if it shows no status there, please [report it](https://github.com/Zagrthos/TF3-DRPC/issues).

## [0.1.0] - 2026-10-24

The first release.

**The mod** writes your game's state (date, rank, mode, network and money) to the game's log every 10 seconds.
It changes nothing in your game, keeps no data in your savegame, and achievements stay available.
Turn it on once per savegame.
It is for PC only (Windows and macOS) and needs the companion app.
On its own, or on PS5 and Xbox, it has no visible effect.

**The companion app** shows that state in your Discord status:

- Your company's rank and the in-game date, the game mode (Tycoon, Sandbox, map editor), a campaign mission's name, "Paused" and the time played
- Six looks for your status: Career, Network, Era, Alternating, Minimal, or your own text with placeholders, with a live preview and a tooltip on each look
- 13 languages, "Same as the game" by default
- An optional "Get Transport Fever 3" button below your status
- A light, dark or system theme for the settings window, and buttons to this project on GitHub and to the mod on mod.io

It runs from the extracted zip, needs no installation, sits in the Windows tray or the macOS menu bar, and writes only to the `DATA` folder next to itself.

**Good to know**

- The app isn't code-signed yet.
  Windows shows a SmartScreen warning, and macOS blocks the first start.
  The [README](https://github.com/Zagrthos/TF3-DRPC#3-get-the-companion-app) explains what to do.
- The macOS app is experimental and needs a Mac with Apple silicon and macOS 26 or later.
- The app runs on .NET 11 RC2, a release candidate with a go-live licence.
  An update to the final .NET 11 will follow.

[Unreleased]: https://github.com/Zagrthos/TF3-DRPC/compare/v0.1.1...HEAD
[0.1.1]: https://github.com/Zagrthos/TF3-DRPC/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/Zagrthos/TF3-DRPC/releases/tag/v0.1.0
