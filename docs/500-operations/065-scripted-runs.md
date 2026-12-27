---
title: Scripted test runs
type: runbook
summary: Drive the game and the app by script for a test run, from the preparation to the restore of the game's settings.
audience: [agent, human]
covers: [tools/test-run/run-game.ps1, tools/test-run/tf3ctl.ps1, tools/test-run/ui-tests.ps1, tools/test-run/game-tests.ps1, tools/install-mod.ps1]
last_reviewed: 2026-12-23
status: current
---

# Scripted test runs

How to run the scripts that drive Transport Fever 3 and the TF3-DRPC companion app in place of the [manual steps](015-manual-test.md): they start and quit the game, take screenshots and check the app's settings window against the running game.
It changes the game's settings for the run and puts them back at the end.
Follow it from the top and skip no check.

**Last run:** 2026-10-24 on Windows and on the Mac with build 40425 of the game.

What each script does, how they work and what the screen checks see is in [the test-run scripts](075-test-run-scripts.md).
The values in angle brackets are explained in [placeholders to replace](075-test-run-scripts.md#placeholders-to-replace).

## Before you start

- Windows, or macOS for the game scripts, and PowerShell 7.6 or later (`pwsh`).
  Run the commands in a PowerShell session at the root of the repository.
- On macOS: the Xcode command line tools (`swiftc`), and for the app that runs the scripts (Terminal, VS Code) the **Accessibility** permission for the input and **Screen Recording** for the screenshots (System Settings → Privacy & Security).
  [common.ps1](../../tools/test-run/common.ps1) compiles `tf3mac.swift` into `artifacts/bin/tf3mac` on first use.
  The screen checks and the calibration need no further tool, because `tf3mac pixels` (ImageIO) reads the pixels of a screenshot.
- WinApp CLI 0.7 on the `PATH` (`winapp ui ...`), for `apptext.ps1`, `hovershot.ps1`, `ui-tests.ps1` and `game-tests.ps1`.
- Transport Fever 3 through Steam, with the mod linked (a symbolic link on macOS) and activated in a savegame, as in [before you start](015-manual-test.md#before-you-start):

  ```powershell
  ./tools/install-mod.ps1
  ```

- Discord desktop, running and logged in.
- A published copy of TF3-DRPC outside the repository, started from there, which on Windows has its own `DATA` folder next to the exe.
  Publish, then copy the output:

  ```powershell
  Push-Location companion
  dotnet publish Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r win-x64
  Pop-Location
  ```

## Steps

1. With the game closed, prepare its settings.
   Leave `-Language` out to keep the game's language.

   ```powershell
   ./tools/test-run/run-game.ps1 prepare -Language <code>
   ```

   **Expect:** `settings.lua` is backed up, `screenMode` is `BORDERLESS` and on Windows `vsync` is `true` ([why](../600-knowledge/015-known-traps.md)), and with `-Language` `profile.lua` is backed up and holds the new language.
   On macOS the game starts in `BORDERLESS` already, and `vsync` stays as it is.
   A file that has these values already gets no backup, and the script prints "Nothing changed, no backup made".
   **Otherwise:** the script refuses while the game runs, so close the game first.
   "A backup exists already" comes from a run that was broken off: do the last step first, then start again.

2. Start the published app from its own folder, then start it a second time to show the settings window.

   ```powershell
   Start-Process "<app folder>/TF3-DRPC.exe"
   Start-Process "<app folder>/TF3-DRPC.exe"
   ```

   **Expect:** the settings window of the app.
   **Otherwise:** look in the app log ([where to look](015-manual-test.md#where-to-look)).

3. On Windows, check the settings window before the game starts.
   The script compares the preview with the sample values, and the app shows the last real status instead once the game has written one.
   The presets still have their default texts, and `DATA/settings.json` exists.
   A new copy writes that file only after a change, so switch the theme once and back.
   `-Language <code>` is needed when the app's setting is not the language you test.

   ```powershell
   ./tools/test-run/ui-tests.ps1 -AppFolder "<app folder>"
   ```

   **Expect:** a `PASS` line for each step and no `FAIL` line.
   **Otherwise:** `FAIL setup` means that `settings.json` or the settings window is missing.
   When the date of the preview is wrong, the app has seen a status already, so exit it and start it again.

4. Start the game through Steam.

   ```powershell
   ./tools/test-run/run-game.ps1 start
   ```

   **Expect:** the script waits for `Main menu is ready` written after the process start, then until the Mod Hub downloads are finished, and prints the progress.
   While they run the main menu shows a progress bar under the account box, and loading a game then must be avoided.
   The game log has no line for the end of the downloads, so the script looks at the bar on screenshots (every 10 s, up to `-DownloadTimeoutSeconds`, default 900).
   **Otherwise:** on macOS the download bar isn't calibrated, so the script prints a warning and doesn't wait, and you wait by hand.
   When the game's update information covers the main menu, close it.

5. Load the savegame.

   ```powershell
   ./tools/test-run/run-game.ps1 load -SaveName <your save>
   ```

   **Expect:** the script checks that the main menu is showing and waits for downloads again, clicks the "Load Game" tile, types the name into the filter box and clicks the first card's Load Game button.
   It waits for `Loading game from file`, prints that log line with the file that loads, and from 15 s on clicks "Start Game" every 20 s until `Game is ready` arrives, because the game writes that line only after the click.
   **Otherwise:** check the file in the printed line: without `-SaveName` the script loads the first card, the save written last.

   Where the screen checks are not calibrated, the check of the main menu and the wait for downloads are skipped with a warning.
   `continue` is the old name of `load`: the scripts don't use the "Continue" tile, which the game has in some builds and not in others, and "Load Game" stays where it is.

6. Run the checks of the app in the game.
   `custom` reads the save name from the last status line when you leave `-SaveName` out, and `-Language <code>` is needed when the app's setting is not the language you test.

   ```powershell
   ./tools/test-run/game-tests.ps1 -Phase presets -AppFolder "<app folder>"
   ./tools/test-run/game-tests.ps1 -Phase alternating -AppFolder "<app folder>"
   ./tools/test-run/game-tests.ps1 -Phase custom -SaveName <your save> -AppFolder "<app folder>"
   ```

   **Expect:** a `PASS` line for each step of a phase and no `FAIL` line.
   **Otherwise:** read the message of the `FAIL` line and the screenshots in `tools/test-run/artifacts/`.

7. Optional: take a picture of the game without its HUD ([photo mode](075-test-run-scripts.md#the-screen-checks)).

   ```powershell
   ./tools/test-run/tf3ctl.ps1 photo tools/test-run/artifacts/game.png
   ```

   **Expect:** the picture at the path, without HUD.
   **Otherwise:** check that the game menu is closed and that the set has the eye icon's point and the photo mode check ([calibrate](055-calibration.md)).

8. Quit the game without saving.

   ```powershell
   ./tools/test-run/run-game.ps1 quit
   ```

   **Expect:** the script opens the game menu if it is closed, clicks Quit and Return to Desktop, waits for the process to end and reports the `Normal shutdown` or `Ungraceful exit` line.
   Where the screen checks are not calibrated, it warns and goes blind: Escape, then the Quit and Return to Desktop points.
   **Otherwise:** run it with `-NoMenuCheck`, or open the menu by hand ([limits of a run](#limits-of-a-run)).

9. With the game closed, put its settings back.
   The game rewrites both files when it quits, so restore only after the game has ended.

   ```powershell
   ./tools/test-run/run-game.ps1 restore
   ```

   **Expect:** the original `settings.lua` and `profile.lua` are back.
   **Otherwise:** the script refuses while the game runs, so wait until the process has ended.
   "Nothing to restore" is right when the first step made no backup.

## Undo

`run-game.ps1 restore` in the last step puts the game's settings back, also after a step that failed.

## Afterwards

- Close the app, and delete its copy and the savegames that you made for the test.
- Write in the pull request what ran and with which build of the game ([validation of a change](../000-handbook/055-validation.md)).

## Limits of a run

- **The in-game menu has state:** Escape opens and closes it, also closes only the Quit flyout when that is open, and an open window first.
  `quit` handles that by looking (see [the screen checks](075-test-run-scripts.md#the-screen-checks)).
  In a campaign mission Escape first skips the mission's dialogue and closes its tutorial pop-ups, and during the opening dialogue the menu button doesn't open the menu either; closing the window (`CloseMainWindow`) does.
  In those cases use `-NoMenuCheck` or open the menu by hand.
- **Without `-SaveName`, `load` loads the save written last.**
  After a test save is deleted it can load another one (a tutorial such as `tutorial_temperate_1`, where the mod doesn't run), so check the line that `load` prints.
  With a name, the first card of the filtered list loads; a filter that matches several saves gives the newest of them.
- **The language of the game can't change in a running game,** so set it with `prepare -Language` while the game is closed.
  The app follows the game language only when its setting is "Same as the game", and then also changes.
- **One display:** clicks go to screen coordinates and screenshots to the window's own picture; other layouts weren't tried.
- **The game keeps running** between two checks, so the date, the money and even the rank change; the checks use patterns and the latest status line, not fixed values ([known traps](../600-knowledge/015-known-traps.md)).
- **Input needs the foreground:** an input script refuses to act when another window is in front, so do not touch the keyboard or the mouse during a run.
  On macOS the TF3-DRPC settings window opens over the full-screen game and stays in front until it is closed, so close it before sending input to the game.
- **Overlays:** an external performance overlay (FPS or CPU at the top centre, for example) can appear in the pictures of `tf3ctl.ps1 shot`; the pixel checks look elsewhere.
  Photo mode pictures are free of it.
- **Keep Discord out of the pictures** ([known traps](../600-knowledge/015-known-traps.md)): `shot.ps1` and `hovershot.ps1` copy a screen region, so keep Discord out of that region, and read the presence text in the app's settings window (`apptext.ps1`) instead.
