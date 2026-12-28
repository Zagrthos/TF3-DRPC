---
title: Test by hand on Windows
type: runbook
summary: Test the app by hand with the game and Discord on Windows, and where to look when something is wrong.
audience: [agent, human]
covers: [tools/install-mod.ps1, companion/Tf3Drpc.App/Tf3Drpc.App.csproj]
last_reviewed: 2026-12-28
status: current
---

# Test by hand on Windows

How to check the mod and the companion app by hand on Windows, when a change affects what runs with the game or Discord.
It changes the settings of the copy of the app under test and uses savegames for the test.
Follow it from the top and skip no check.

**Last run:** 2026-12-24 on Windows 11 with build 40464 of the game and the release zip of 0.1.1 ([record](../700-records/015-release-0-1-1.md)).

What differs on macOS is in [test by hand on macOS](045-manual-test-macos.md).
The automated tests (`dotnet test TF3-DRPC.slnx`) cover the Core, including the monitor's tick (`GameMonitor`).
They can't cover the game, Discord or the MAUI app (its timer loop and UI).
[Validation of a change](../000-handbook/055-validation.md) says which change needs this run, and the scripted version of these steps is in [scripted test runs](065-scripted-runs.md).

## Before you start

- The mod is linked into the game, which then loads it from this repository, so the branch you have checked out is the mod you test ([work on the mod](../200-development/035-mod-development.md)):

  ```sh
  pwsh ./tools/install-mod.ps1
  ```

- **The mod is active in the savegame, and the savegame is saved once.**
  Load dialogue → gear button next to the savegame → tick "Discord Rich Presence" → load → save right away under the same name.
  - Without the save, the activation counts only for that one load.
    The mod list printed when a savegame loads (`Active mods:` in the game log) shows whether `zagrthos_drpc` is active.
  - Campaign missions always start with only their own mod, so the mod never runs there.
- The app is published ([build and publish](../200-development/025-build-and-publish.md#steps)):

  ```sh
  dotnet publish companion/Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r win-x64
  ```

- A copy of the publish folder outside the repository, without a `DATA` folder, has its `TF3-DRPC.exe` started from there.
  The app writes its `DATA` folder next to the exe.
- The Discord desktop app is running and logged in.

## Steps

The texts follow the game language ("Same as the game"), and the examples are German.
Discord accepts an update at most every 15 s, so each change can take that long to show.

1. Start the game.

   **Expect:** "Spiel wird gestartet", then "Im Hauptmenü", with a timer that counts from the game start.
   The settings window shows "Transport Fever 3 · Build `<number>`" under the game status, which Discord doesn't get.
   **Otherwise:** look in the app log for the game process, the paths and the state changes ([where to look](#where-to-look)).

2. Load a savegame with the mod: "Spiel laden" in the main menu, the save's card, then "Spiel starten" if the loading screen shows it.

   **Expect:** "Laden...", then about 10 to 15 s after the game is ready the rank (for example "Mechaniker") and below it month and year (for example "September 1905").
   The timer starts at 0.
   **Otherwise:** look for `Active mods:` and `[drpc-status]` lines in the game log.

3. Pause with the pause button (Space) and wait about 15 s.
   Resume, open the game menu (Escape) and wait at least 40 s.
   Close the menu, resume and wait about 20 s.

   **Expect:** " · Pausiert" after the date while paused, with rank and date unchanged.
   It shows again in the game menu, now because no status line arrives, and it disappears after you resume.
   **Otherwise:** check the `speedup` of the status lines and [why the timing is like this](#why-the-timing-is-like-this).

4. Choose the tray menu → Language → English.

   **Expect:** the tray menu switches to English at once, and Discord within about 15 s ("Mechanic", "September 1905").
   **Otherwise:** look for the language change in the app log.

5. Double-click the tray icon, close the window, then start a second `TF3-DRPC.exe`.

   **Expect:** the settings window opens centred on the main display, showing the game state and the Discord connection, and closing it only hides it.
   The second start exits at once, and the running app shows its window.
   **Otherwise:** look in the app log of the first instance.

6. In the settings window, choose each preset of "Statusanzeige" in turn.

   **Expect:** within about 15 s: Netzwerk "Linien 44 · Fahrzeuge 118" / "Stationen 74 · 1905", Epoche "Jahr 1905 · Tropisch" / "Mechaniker", Minimal "Im Spiel · 1905", with the values of your save.
   Abwechselnd shows Karriere, Netzwerk and Epoche in turn, about every 45 s.
   The preview shows the same without "Beispielwerte", and `settings.json` keeps the preset.
   **Otherwise:** compare the preview with the values of the last `[drpc-status]` line.

7. Choose "Design" → "Heller Modus", then "Dunkler Modus", then "Wie im System".

   **Expect:** the window switches at once, and "Wie im System" follows the Windows setting (Settings → Personalisation → Colours).
   `settings.json` keeps `"theme"` as `"light"`, `"dark"` or `"system"`.
   **Otherwise:** look for the setting change in the app log.

8. Open the "Statusanzeige" list and hover an entry.

   **Expect:** a tooltip with that preset's two lines and the current values, and for Abwechselnd its three layouts.
   **Otherwise:** look in the app log for errors.

9. Choose "Benutzerdefiniert" and type `{rank} · {balance}`, `{companyValue} · {saveName}` and `{climate} · {passengers}`.

   **Expect:** the preview at once and Discord within about 15 s: "Mechaniker · $25M" / "$79M · `<savegame name>`", with the values of your save.
   `settings.json` has the templates a second after typing, and 🔒 marks the private placeholders.
   **Otherwise:** compare `settings.json` with what you typed.

10. Type a second line of 150 characters and pause the game.

    **Expect:** the second line is shortened and ends in "… · Pausiert".
    **Otherwise:** compare with the preview, which shows what the app sends.

11. Type a template and press Exit within a second, once in the window and once through the tray menu.
    Start the app again after each.

    **Expect:** the app quits, and `settings.json` has the new template.
    **Otherwise:** the pending edit was lost, so look in the app log of that run.

12. Turn on the switch "Schaltfläche zum Steam-Store zeigen", look from a second Discord account, then turn it off.

    **Expect:** the preview shows a frame "Hol dir Transport Fever 3" under its lines, and within about 15 s others see the button "Hol dir Transport Fever 3" below your status, which opens the Steam page.
    The button disappears after you turn the switch off.
    You can't see your own button, so note it if you had no second account.
    **Otherwise:** look for an error reply of Discord in the app log.

13. Start a new game on a generated map ("Neues Spiel" → a climate) with the preset Custom and `{saveName}` in a line, and look before the first save.
    Do the same on a ready-made map ("Benutzerdefinierte Karte spielen").

    **Expect:** on the generated map Discord shows "New Game" (or the chosen language's text, for example "Nouvelle partie" after switching to French) instead of the game language's "Neues Spiel", and after saving it the real name.
    The ready-made map shows the map's name until it is saved, because the game names the savegame after the map.
    **Otherwise:** compare the `saveName` of the status line with the game language's `New Game` text.

14. Leave the savegame.

    **Expect:** "Im Hauptmenü".
    **Otherwise:** look for `Game is stopped` or `Main menu is ready` in the game log.

15. Start campaign mission 1.

    **Expect:** "Kampagne · Mardi Gras retten".
    **Otherwise:** look for the `Campaign/mission:` line in the game log.

16. Load a map in the map editor ("Karten-Editor") with the mod ticked under "Mods hinzufügen" in its gear dialogue, then open the editor's menu for 30 s.

    **Expect:** the rank, the mode and the date, for example "Junior · Map Editor · June 1960" in English.
    " · Pausiert" never appears, also not with the menu open, because time doesn't run there and the mod always writes `speedup` 0.
    **Otherwise:** check `isMapEditor` and `speedup` in the status lines.

17. Start a new game with the built-in mod "Tycoon" and this mod ticked in its "Mods" tab.

    **Expect:** "Tycoon · Juni 1960": the Tycoon mod fixes the rank at Tycoon, so the mode isn't shown again ("Tycoon · Tycoon").
    **Otherwise:** check `isTycoon` and `rank` in the status line.

18. Start a new game with the built-in mod "Sandkastenmodus" and this mod ticked.

    **Expect:** the rank, the game's text for the sandbox mode and the date.
    **Otherwise:** check `isSandbox` in the status line.

19. Load a copy of the savegame with the mod unticked in its gear dialogue, and delete the copy afterwards.

    **Expect:** the game log shows `Removing entity … for GameScript zagrthos_drpc::/drpc/drpc.gs`, and with no status line the app shows "Spielt" once the game is ready.
    **Otherwise:** look for `Active mods:` in the game log.

20. Close the game window while a game runs.

    **Expect:** `Quit requested` in the game log, and if the game stays open in its menu, the presence stays too.
    **Otherwise:** look at the last lines of the game log.

21. Quit the game.

    **Expect:** the presence disappears within a few seconds.
    **Otherwise:** look for `Normal shutdown. Bye!` in the game log and the end of the game process in the app log.

22. Choose Exit in the tray menu, start the app again and press Exit in the settings window.

    **Expect:** each time the tray icon disappears and the process ends.
    **Otherwise:** look in the app log, then end the process by hand and report it.

## Undo

Delete the copy of the app and the savegames that you made for the test.
`pwsh ./tools/install-mod.ps1 -Remove` unlinks the mod again.

## Afterwards

- Do the [other checks](#other-checks) that the change calls for.
- Write in the pull request which steps were done ([validation of a change](../000-handbook/055-validation.md)).

## Why the timing is like this

- **Status lines:** the mod writes one every 10 s of real time.
- **Pause:** with the pause button the mod keeps writing, with `speedup` 0.
  While the game menu is open its `guiUpdate` doesn't run and no line arrives, so the app counts the game as paused after 20 s without a status line.
- **Previous session:** at start the game log still holds the previous session until the game truncates it.
  The app ignores lines stamped before the game process started.

## Where to look

| What | Where |
|---|---|
| Game log, with the mod's `[drpc-status]` lines | `<steam>\userdata\<steam-account>\3493540\local\crash_dump\stdout.txt`; `<steam>` is `~/Library/Application Support/Steam` on macOS |
| Active mods of the loaded savegame | `Active mods:` in the same log |
| App log | `DATA\logs\TF3-DRPC_<yyyy-MM-dd>.log` next to the exe, and on macOS `~/Library/Application Support/com.zagrthos.tf3drpc/logs/`: start, paths found, state changes, the game build, language, setting changes (theme, preset, templates, store button), Discord connection |
| Mod errors | `[drpc] reading <name> failed`, `[drpc] <key> has an unexpected type <type>` or `[drpc] writing the status failed` in the game log; each is logged once per name until the game is restarted |

Useful one-liners in Git Bash on Windows or in a shell on macOS; set `L` with the line for your system:

```sh
L="/c/program files (x86)/steam/userdata/<steam-account>/3493540/local/crash_dump/stdout.txt"              # Windows
L="$HOME/Library/Application Support/Steam/userdata/<steam-account>/3493540/local/crash_dump/stdout.txt"  # macOS
grep -c "zagrthos_drpc (rev" "$L"                                    # mod active in this load?
grep -n -E "Game is ready|\[drpc|Game is stopped" "$L" | cut -c1-200  # status cadence and errors
```

## Other checks

- **Live Discord test without the game:** run it as in the [testing strategy](../200-development/045-test-strategy.md#automated-tests).
  It shows "Test / Test" with the button "Get Transport Fever 3" on your profile for 5 s, and fails if Discord answers with an error.
- **Translations in the exe:** the count must be 1 (on macOS the file is `TF3-DRPC.app/Contents/MacOS/TF3-DRPC`):

  ```sh
  grep -c -a "Spiel wird gestartet" "<app folder>/TF3-DRPC.exe"
  ```

  Native AOT drops them silently if `AddReferenceSatellitesToIlc` breaks.
- **Writes outside the data folder:** set a marker file, run the app for a while, then list files newer than the marker.
  Keep it bounded: about three levels deep in `%LOCALAPPDATA%`, `%APPDATA%`, `Documents` and `%TEMP%`, with a time limit.
  Also query the registry keys `HKCU\Software\TF3-DRPC` and `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
  On macOS: three levels deep in `~/Library` (`Application Support`, `Preferences`, `Caches`, `Containers`, `Saved Application State`, `HTTPStorages`, `WebKit`, `Logs`), `~/Documents` and `$TMPDIR`, filtered for `tf3drpc` and `zagrthos`, without the app's own data folder.
  A full trace is not part of the check, because this bounded one is enough ([portable operation](../400-reference/companion/045-portable-operation.md#check)).
- **Locked daily log:** create `DATA\logs\TF3-DRPC_<today>.log` and hold it open with `FileShare.None` (for example from a PowerShell `[System.IO.FileStream]`), start the app and open the settings window with a second start.
  A red message says the log file can't be written, and no message about settings appears.
  Release the file and the next start logs normally.
- **Accessible names:** with the settings window open, list its controls with WinApp CLI 0.7:

  ```sh
  winapp ui inspect -a <pid> --interactive
  ```

  It lists the pickers, the template entries, the switch and the three buttons with their names ("Design", "Sprache", "Statusanzeige", "Erste Zeile", …), not empty, and each has its `AutomationId` ([settings window](../400-reference/companion/065-settings-window.md#accessibility)).
  On macOS read `AXDescription` of the window's controls through the Accessibility API.
  A control scrolled out of view takes `AXPress` only after `AXScrollToVisible`, as VoiceOver does.
- **Minimum window with long texts:** set all three custom templates to 150 characters and make the window as small as it goes (400 × 500).
  The preview lines end in "…" after two lines, and the pickers and Exit stay on screen.
  The title bar shows the icon, the name and the version, and the text of the switch wraps beside it.
- **Keyboard:** close the window, open it again and use only the keyboard.
  Tab reaches the three pickers, the template fields with the preset Custom, the switch, "GitHub", "mod.io" and "Beenden" in this order, each with a visible focus, and the space bar turns the switch.
- **Contrast theme:** turn on a contrast theme (Settings → Accessibility → Contrast themes) while the window is open, with the store button on and, for a warning, the locked daily log of above.
  The warning, the secondary text, the separator lines and the border of the preview button take the colours of the theme at once, and everything stays readable.
  Change to another contrast theme, edit a colour of the theme that is on, then change to none: the window follows each time.
  Start the app once with a contrast theme on, and the window has its colours from the start.
- **Administrator rights:** right-click `TF3-DRPC.exe` and choose **Run as administrator**.
  A warning in the system's language says the app doesn't run with administrator rights, and after OK no process and no tray icon is left.
  With Discord started as administrator and the app started normally, the app shows that it isn't connected, because the owner check skips the elevated pipe.
  On a test machine with UAC off (or as the built-in Administrator), the app starts without the warning and connects to Discord.
- **Discord quitting and starting:** quit Discord while a game runs.
  The app logs one `DiscordConnectionLost` warning and shows that it isn't connected, with no warning repeated after it.
  Start Discord again, and the app connects within about 15 s and sends the presence again.
- **Screen reader:** take the published app, because a Debug build can give a button its name in another way, and start Narrator (Ctrl+Win+Enter), bring the settings window to the front and press Tab through it.
  Narrator speaks each control's name ("Design", "Sprache", "Statusanzeige", "Erste Zeile", …, "Beenden"), each button's name once, and for the switch whether it is on.
  In scan mode (Caps Lock+Space), H jumps between the headings "Vorschau", "Design", "Sprache" and "Statusanzeige".
  Then close the window, make the daily log unwritable as under "Locked daily log", start the app with Narrator running and open the window.
  Narrator reads the warning once, and not again while the window stays open.
  Only a person can listen to it.
- **The image tooltip in Discord:** with a custom "Bild-Tooltip" template, open your own profile in Discord and hover the large image.
  It shows the template's text.
  Check this yourself and never screenshot the Discord window (see [known traps](../600-knowledge/015-known-traps.md)).
- **Smoke test of a publish:** start the exe and check `TrayCreated` in the app log after a few seconds.
  Start it a second time (it must exit), stop the first with `Stop-Process`, and delete the publish folder's `DATA` again.
