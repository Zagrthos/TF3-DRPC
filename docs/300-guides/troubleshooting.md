---
title: Troubleshooting
type: guide
summary: What to do when Discord shows nothing or too little, when the app does not start or cannot save its settings, and how to report a problem.
audience: [agent, human]
covers: [companion/Tf3Drpc.Core/Resources/Texts.resx, companion/Tf3Drpc.Core/Constants/DiscordIpcConstants.cs, companion/Tf3Drpc.Core/Constants/MonitorConstants.cs, companion/Tf3Drpc.App/Platforms/Windows/AdministratorUtils.cs]
last_reviewed: 2026-12-30
status: current
---

# Troubleshooting

Open the [settings window](settings.md) first.
Its top tells you whether the app sees your game and whether it is connected to Discord, and that usually shows which part to look at.

## Discord shows nothing

- **The window says "Transport Fever 3 isn't running".**
  Start the game, because the app connects to Discord and shows your status only while the game runs.
- **The game runs, but the window says "Not connected to Discord".**
  Start the Discord desktop app and log in, because the browser version can't receive a status.
- **The window says "Connected to Discord".**
  Allow sharing your activity in Discord's activity privacy settings.

## Only "Playing" appears

- **The mod isn't turned on in this savegame.**
  [Turn it on](../../README.md#2-turn-the-mod-on-for-your-game) in the savegame's gear dialogue, load the game and save once.
- **The app can't find the game's files.**
  Then its [log](#report-a-problem) says "The game's files were not found yet".
  The app looks again every 15 seconds, so give it a moment, and report the problem if nothing changes.

## The status is late

- **You changed something just now.**
  Discord accepts a new status at most every 15 seconds.
- **It says "Paused" although the game runs.**
  You had the game menu (Escape) open.
  The status is right again within about 30 seconds after you close the menu.
- **It says "In the main menu" while the game creates a new map.**
  The game doesn't report this step, and the status changes once the map is ready.

## The app doesn't start

- **Windows shows "Windows protected your PC".**
  The app isn't signed yet, and [First start on Windows](../../README.md#first-start-on-windows) shows how to continue.
- **macOS says that it can't verify the app.**
  The reason is the same, and [First start on a Mac](../../README.md#first-start-on-a-mac-experimental) shows how to allow it.
- **The app says that it doesn't run with administrator rights.**
  Start it normally, without "Run as administrator", because it can't reach Discord otherwise.
- **It stops with "The current CPU is missing one or more of the baseline instruction sets".**
  Your processor is too old for the app, which needs the x86-64-v2 instruction sets (SSE4.2 and POPCNT, among others).

## Settings aren't saved

- **On Windows,** move the app's folder to a place where you can write, for example your Documents folder.
- **On a Mac,** check that your account can write to `~/Library/Application Support/com.zagrthos.tf3drpc`.

## Report a problem

If nothing here helps, open a [bug report](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=10-bug-report.yml).
It asks for the versions of the app and the game, which the settings window shows, and for the app's log:

- **On Windows** the log is in the folder `DATA\logs` next to the app.
- **On a Mac** it is in the folder `logs` that **Open Data Folder** in the menu of the icon leads to.
  Version 0.1.1 and older keep it in `DATA/logs` next to the app.

> [!WARNING]
> A bug report is public.
> Remove your user name and other personal details from the log before you paste it.
