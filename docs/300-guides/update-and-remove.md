---
title: Update and remove
type: guide
summary: Bring the companion app to a new version without losing your settings, or remove the app and the mod completely.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Platforms/Windows/WindowsPathService.cs, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacPathService.cs, companion/Tf3Drpc.Core/Services/General/DataFolderMover.cs, tools/build-release.ps1]
last_reviewed: 2026-12-30
status: current
---

# Update and remove

The app doesn't look for updates by itself.
The [releases page](https://github.com/Zagrthos/TF3-DRPC/releases) has the newest version and says what is new in it, also when the mod changed.
Choose **Exit** in the menu of the icon before you update or remove the app.

## Update on Windows

1. Download the new zip.
2. Extract it to the same place as the old version and let Windows replace the files.
3. Start `TF3-DRPC.exe`.
   Windows may show [its warning](../../README.md#first-start-on-windows) again.

Your settings stay, because they are in the folder `DATA` next to the app and the zip doesn't contain that folder.

## Update on a Mac

1. Download the new zip and open it.
2. Move the new `TF3-DRPC.app` with Finder to where the old one is, and replace it.
3. [Allow the app](../../README.md#first-start-on-a-mac-experimental) once more and start it.

Your settings stay, because they are in your Library and not in the app.

Version 0.1.1 and older keep them in a folder `DATA` next to the app instead.
A newer version takes over that folder at its first start and then deletes it, and it finds the folder only when you put the new app in the same place.

## Remove the app

> [!WARNING]
> This also deletes your settings and your own status texts.
> Copy the texts first if you want to use them again.

**On Windows,** delete the app's folder.
It holds everything, and the app leaves nothing in the registry or in your other folders.

**On a Mac,** delete these two:

- `TF3-DRPC.app`, and the folder `DATA` that version 0.1.1 or older made next to it
- the folder `~/Library/Application Support/com.zagrthos.tf3drpc`, which **Open Data Folder** in the menu of the icon shows you before you exit the app

macOS itself also writes two small files about the window.
Delete them too if you want nothing left behind:

```bash
rm -f ~/Library/Preferences/com.zagrthos.tf3drpc.plist
rm -rf ~/Library/Saved\ Application\ State/com.zagrthos.tf3drpc~iosmac.savedState
```

## Remove the mod

Unsubscribe from **Discord Rich Presence** in the game's Mod Hub.
The mod keeps no data in your savegames, so you can remove it at any time.
