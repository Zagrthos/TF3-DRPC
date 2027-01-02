---
title: Portable operation
type: reference
summary: The data folder of each system, what the app never writes, the take-over of the old folder on the Mac and the log files.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Services/General/PathServiceBase.cs, companion/Tf3Drpc.App/Platforms/*/*PathService.cs, src/SharedCode/Logging/DailyLogFileUtils.cs, companion/Tf3Drpc.App/Services/General/AppLifecycleService.cs, companion/Tf3Drpc.Core/Services/Settings/SettingsStore.cs, companion/Tf3Drpc.Core/Services/General/DataFolderMover.cs]
last_reviewed: 2026-12-28
status: current
---

# Portable operation

This page says where the [companion app](005-overview.md) writes, what it never writes, how the Mac app takes over the folder of an earlier version and how the log files work.
The app has no installer: it runs from the extracted zip.
On Windows it writes only into a `DATA` folder next to its own files, so a player extracts it anywhere and nothing is left behind.
On the Mac it writes only into its own folder in the Library of the user, because macOS can run a downloaded app from a place where it cannot write.
The rule for contributors is in [portable app](../../000-handbook/145-portable-app.md).
Last checked on the Mac on 2026-10-20, before the data folder moved into the Library.

```text
TF3-DRPC/                    ← extracted zip on Windows, anywhere the user likes
├── TF3-DRPC.exe + DLLs
├── LICENSE.txt, THIRD-PARTY-NOTICES.txt
└── DATA/                    ← created on first start
    ├── settings.json
    └── logs/TF3-DRPC_<yyyy-MM-dd>.log

~/Library/Application Support/com.zagrthos.tf3drpc/    ← on the Mac, created on first start
├── settings.json
└── logs/TF3-DRPC_<yyyy-MM-dd>.log
```

## Where the data folder is

On Windows it is `DATA` next to the executable (`AppContext.BaseDirectory`).
On the Mac it is the Application Support folder of the user, as `NSSearchPath` names it, plus the bundle identifier.
It never depends on where `TF3-DRPC.app` is.
**Open Data Folder** in the menu bar menu opens it in Finder, because Finder hides the Library.

## The take-over of the old folder on the Mac

Versions up to 0.1.1 kept a `DATA` folder beside the `.app`.
The Mac app looks for that folder at each start and moves its files before it probes the data folder and opens its log ([DataFolderMover](../../../companion/Tf3Drpc.Core/Services/General/DataFolderMover.cs)).
So an update takes over the old folder when the new app is moved with Finder to where the old one was.

- The folder counts as the app's only when it holds a daily log or a `settings.json` with the keys `language` and `storeButton`, which every version wrote.
  Another program or the user can have a folder of that name in the same place, and that one is not touched, also when it is empty.
- Only files that the app wrote count: `settings.json`, the temporary file `settings.json.tmp` of those versions, leftovers of the write test and the daily logs directly in `logs`.
  The temporary file and the leftovers are deleted and not copied.
- Each file is copied to a temporary name, written to the disk, read back, compared byte by byte and only then given its name, without overwriting.
  A log keeps the time of its last writing, which the clean-up of old logs goes by.
- The old files are deleted only after every file was copied and compared.
  Then `logs` and `DATA` are removed when they hold nothing or only the `.DS_Store` of Finder, so any other file that is not the app's keeps its folder.
- A file that is already in the data folder with the same content counts as copied, so an interrupted take-over ends at the next start.
- A file of the same name with other content in the data folder wins, and the old folder keeps all its files.
- A link in the place of the old folder, the data folder, a log folder or a file is not followed, and nothing is deleted.
- A file that cannot be copied or deleted stays, the app starts as usual, and the next start tries again.
  Settings that could not be copied are replaced by the defaults for that run, and the app writes no `settings.json` until the player changes a setting.
  Such a change then counts as other content, and so does the log of a day that both folders have, so the old folder stays from then on.
- The log says once at each start when the folder was taken over, kept or could not be taken over.

## Nothing outside

No registry, no `%APPDATA%`/`%LOCALAPPDATA%`, no `~/Library/Preferences`, and nothing in `~/Library/Application Support` but the app's own folder.
So no MAUI `Preferences`, `SecureStorage` or `FileSystem.AppDataDirectory`, and no start with the system (registry `Run` key or login item).

## Not writable

- When the data folder can't be written (for example when the app was extracted into `Program Files` on Windows), the app shows a message and saves nothing.
  It still reads a `settings.json` that is there, and uses the defaults otherwise.
- The message asks to move the app's folder on Windows and to check the account's rights on the folder in the Library on the Mac.
- The same message appears when saving a setting failed; changing any setting again retries the save.
- A save probes the data folder again when it wasn't writable, so a folder repaired while the app runs is noticed and the message goes away; a save that wasn't written counts as failed.
- A template edit still waiting for its save is kept on both Exit routes: the lifecycle service raises `Exiting` on the UI thread before it quits, and the settings view model saves the edit then.

## macOS App Translocation

- macOS starts a quarantined app that was not moved with Finder from a hidden read-only copy.
  The app writes into the Library, so it saves as usual.
- Such a start finds no `DATA` folder beside itself, so it takes over nothing until the app has been moved once with Finder.
- A check with an ad-hoc-signed copy carrying a user-approved quarantine flag showed the process running from `…/AppTranslocation/…`.
- An unsigned or ad-hoc-signed download is first stopped by Gatekeeper ("Open Anyway" in Privacy & Security); a signed and notarised release avoids that.

## Operating-system data

Operating-system data the app doesn't write itself (for example macOS crash reports or the Windows tray icon cache) is outside its control.
On macOS that includes two small files the system frameworks write before the app can prevent it:

- `~/Library/Preferences/com.zagrthos.tf3drpc.plist` with the window's first frame (AppKit's frame autosave; it can also hold the frames of AppKit's spelling panels).
- `~/Library/Saved Application State/com.zagrthos.tf3drpc~iosmac.savedState` with UIKit's list of scene sessions.

The app turns off window state restoration and further frame saves; stopping the first writes would need private APIs.

## Check

- A bounded check on Windows found nothing outside `DATA/` (see [other checks](../../500-operations/015-manual-test.md#other-checks)).
- On macOS the check ran while the app still kept `DATA` beside the `.app`: the only files seen outside it were the two of [the operating-system data](#operating-system-data), and the bounded check over a 45-minute game run found nothing else (both files were older than its marker).
- A full trace with Process Monitor or `fs_usage` is not part of the check, because the bounded check is enough.

## Logs

- NReco.Logging.File writes one file per day, `logs/TF3-DRPC_<yyyy-MM-dd>.log` in the data folder, and files older than 7 days are deleted at start (a locked file is skipped).
- [DailyLogFileUtils](../../../src/SharedCode/Logging/DailyLogFileUtils.cs) names the file of a day and deletes the old ones.
  It follows no link, so nothing goes from a `logs` folder that is a link, and a linked file stays.
- A day's file holds at most 5 MiB; then NReco goes on in `TF3-DRPC_<yyyy-MM-dd>1.log` and, when that is full too, overwrites the first file, so a day takes at most 10 MiB however much is logged.
- Paths in the log are shortened: the user's home folder is written as `~`, wherever it stands in a path, and the Steam account folder under `userdata` as `<steam-account>`, so a pasted log carries neither (`PathUtils.ForLog`).
  Exceptions are logged as they are, with whatever path they contain.
- The log folder is probed on its own: if it can't be written, or the file logger fails to start, the app runs without a log file.
- A log file that can't be written (for example because another program holds today's file open) is reported once by NReco's `HandleFileError`; the settings window then shows its own warning, separate from the one about settings, through `IPathService.IsLogFileAvailable` and a message.
- NReco can't retry with another name and still report a second failure (it doesn't call the handler recursively), so there is no retry.
- A log folder that was fixed later isn't picked up: the file logger is created only at start.
