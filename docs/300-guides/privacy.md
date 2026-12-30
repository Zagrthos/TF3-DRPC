---
title: Privacy
type: guide
summary: See what your Discord status tells others, what the app reads and writes on your computer, and what never leaves it.
audience: [agent, human]
covers: [companion/Tf3Drpc.Core/Services/Presence/PresencePresets.cs, companion/Tf3Drpc.App/Services/General/PathServiceBase.cs, companion/Tf3Drpc.App/Services/General/LogFileCleaner.cs, companion/Tf3Drpc.App/Platforms/Windows/WindowsPathService.cs, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacPathService.cs]
last_reviewed: 2026-12-30
status: current
---

# Privacy

The app sends your status only to the Discord app on your own computer, and Discord shows it to others like any other game activity.
Nothing else leaves your computer, and there is no telemetry.

## What others see

At first your status shows your rank, the in-game date and the game mode, and in a campaign the name of the mission.
The other looks in the [settings](settings.md#status-appearance) add the size of your network or the climate of your map.

Your money, your company's value and your savegame's name appear only when you add them to [your own status text](your-own-status-text.md) yourself.

To show nothing at all, choose **Exit** in the menu of the icon, and your status disappears.
You can also turn off sharing your activity in Discord's activity privacy settings.

## What the app reads

- The game's log file, where the mod writes the state of your game
- The language setting and the texts of the game, so that your status is in the right language
- Steam's list of your library folders, to find the game

It changes none of these files.

## What the app writes

The app writes its settings (`settings.json`) and a log of the last 7 days (`logs`):

- **On Windows** to the folder `DATA` next to the app.
- **On a Mac** to `~/Library/Application Support/com.zagrthos.tf3drpc`.
  Version 0.1.1 and older use a folder `DATA` next to the app.

It writes nothing to the registry or your other folders, and it doesn't start with your computer.
Only the buttons **GitHub** and **mod.io** in the settings window open another program, which is your browser.
On a Mac, the system itself also writes [two small files](update-and-remove.md#remove-the-app) about the window, which the app can't prevent.

## Keep the folder safe

> [!WARNING]
> Whoever can write to the app's folder can replace the app, and on Windows also change its settings.
> Keep it in a folder that only your account can change, such as one in your Documents folder.
