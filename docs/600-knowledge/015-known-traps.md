---
title: Known traps in test runs
type: reference
summary: Traps of the test runs with the game, and what to do about each.
audience: [agent, human]
covers: [tools/test-run/run-game.ps1, tools/test-run/tf3ctl.ps1]
last_reviewed: 2026-12-23
status: current
---

# Known traps in test runs

The traps of [testing by hand](../500-operations/015-manual-test.md) and of [scripted test runs](../500-operations/065-scripted-runs.md), each with what to do.
Last checked on Windows on 2026-10-18.

- **PowerShell variable names are case-insensitive:** `$P` and `$p` (or `$s` and `$S`) are the same variable, which breaks scripts that use both.
- **The loading screen can wait:** after a savegame or a new game has loaded, the game may show "Spiel starten" and write `Game is ready` only after the click.
  It happened with a new game and with "Fortsetzen", and "Fortsetzen" also started without it.
  A script that waits for that line should take a screenshot and click it when it is there.
- **The game keeps running in the background of a script:** at 4× speed the date, the money and even the rank change between two checks, so compare with the latest status line, not with fixed values.
- **Stutter in the first 30 s after loading** comes from the game spawning industries (`Spawned industry … Connect industry: ~415 ms` in its log), not from the mod or the app.
- **Build and publish traps** (a locked icon file, an old `.pdb` in publish) are in [build pitfalls](005-build-pitfalls.md).
- **Screenshots of the game show only the start splash** while it runs in exclusive fullscreen.
  For a run driven by script, set `screenMode = "BORDERLESS"` in `<userdata>\settings.lua` while the game is closed, and set it back to `"FULLSCREEN"` afterwards; the game rewrites the file when it quits (`run-game.ps1 prepare` and `restore` do both, and refuse while the game runs).
- **Screenshots of the game freeze on Windows while VSync is off**, also in `BORDERLESS`: every picture shows the same old frame (the main menu, for example, while a savegame runs).
  The game then writes `presentMode = Immediate` in the `Swapchain recreated` line of its log, and its frames go to the display past the desktop compositor; `PrintWindow`, a screen copy, WinApp CLI and Windows Graphics Capture all gave the old frame (2026-12-23, build 40464, NVIDIA driver 621.47).
  With VSync on the line says `Fifo` and the pictures are live, so `run-game.ps1 prepare` also sets `vsync = true` on Windows and `restore` puts the old value back.
  `tf3ctl.ps1` and `winshot.ps1` stop with a message instead of taking a picture of the game while the last such line says `Immediate`.
- **The game's update information covers the main menu** at the first start after a game update, and `run-game.ps1 start` waits until someone closes it.
  The game notes in `settings.lua` that it was shown, so `run-game.ps1 restore` brings it back when the backup is older than that.
- **An always-on-top window catches the clicks on Windows:** it stays above the game although the game is in front, and a screenshot doesn't show it, because it holds only the game's own window.
  `tf3ctl.ps1` then refuses the click and names the program; close or move its window.
- **Never take screenshots of the Discord window**; it shows content that has nothing to do with the test.
  Check the presence text in the app's settings window instead; it shows what the app sends.
