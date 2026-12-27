---
title: Known traps in test runs
type: knowledge
summary: Traps of the test runs with the game, by hand or by script, and what to do about each.
audience: [agent, human]
covers: [tools/test-run/run-game.ps1, tools/test-run/tf3ctl.ps1]
last_reviewed: 2026-12-23
status: current
---

# Known traps in test runs

Look here when a test run with the game, [by hand](../500-operations/015-manual-test.md) or [by script](../500-operations/065-scripted-runs.md), behaves strangely.
Traps of the build and the publish, such as a locked icon file or an old `.pdb`, are in [build pitfalls](005-build-pitfalls.md).
Last checked on Windows on 2026-10-18.

## A script breaks with two variables that differ only in case

**Symptom:** a script that uses `$P` and `$p` (or `$s` and `$S`) behaves as if one overwrote the other.

**Cause:** PowerShell variable names are case-insensitive, so both are the same variable.

**Avoid it:** give the two variables different names.

**Seen:** noted 2026-10-24, PowerShell 7.
The entry stays as long as PowerShell ignores the case.

## `Game is ready` does not arrive after loading

**Symptom:** after a savegame or a new game has loaded, the game shows "Spiel starten" and writes `Game is ready` only after the click.
It happened with a new game and with "Fortsetzen", and "Fortsetzen" also started without it.

**Cause:** the loading screen waits for the player.

**Avoid it:** a script that waits for that line takes a screenshot and clicks the button when it is there.

**Seen:** noted 2026-10-24.
The entry can go when the game no longer waits.

## Values change between two checks

**Symptom:** at 4× speed the date, the money and even the rank differ between two checks.

**Cause:** the game keeps running in the background of a script.

**Avoid it:** compare with the latest status line, not with fixed values.

**Seen:** noted 2026-10-24.
The entry stays as long as the checks run while the game runs.

## The game stutters in the first 30 s after loading

**Symptom:** stutter in the first 30 s after a savegame has loaded.

**Cause:** the game spawns industries (`Spawned industry … Connect industry: ~415 ms` in its log), not the mod or the app.

**Avoid it:** wait before you judge how the game runs.

**Seen:** noted 2026-10-24.
The entry can go when the game no longer does this.

## A screenshot of the game shows only the start splash

**Symptom:** every screenshot of the running game shows the start splash.

**Cause:** the game runs in exclusive fullscreen.

**Avoid it:** for a run driven by script, set `screenMode = "BORDERLESS"` in `<userdata>\settings.lua` while the game is closed, and set it back to `"FULLSCREEN"` afterwards, because the game rewrites the file when it quits.
`run-game.ps1 prepare` and `restore` do both, and refuse while the game runs.

**Seen:** noted 2026-10-24, on Windows.
The entry can go when a screenshot works in exclusive fullscreen.

## Screenshots of the game freeze on Windows while VSync is off

**Symptom:** every picture shows the same old frame (the main menu, for example, while a savegame runs), also in `BORDERLESS`.

**Cause:** the game then writes `presentMode = Immediate` in the `Swapchain recreated` line of its log, and its frames go to the display past the desktop compositor.
`PrintWindow`, a screen copy, WinApp CLI and Windows Graphics Capture all gave the old frame.

**Avoid it:** turn VSync on, then the line says `Fifo` and the pictures are live; `run-game.ps1 prepare` also sets `vsync = true` on Windows and `restore` puts the old value back.
`tf3ctl.ps1` and `winshot.ps1` stop with a message instead of taking a picture of the game while the last such line says `Immediate`.

**Seen:** 2026-12-23, build 40464, NVIDIA driver 621.47.
The entry can go when a screenshot shows the live frame with VSync off.

## The update information covers the main menu

**Symptom:** at the first start after a game update, the game's update information covers the main menu, and `run-game.ps1 start` waits until someone closes it.

**Cause:** the game shows it once and notes in `settings.lua` that it was shown.

**Avoid it:** close it by hand.
`run-game.ps1 restore` brings it back when the backup is older than that note.

**Seen:** 2026-12-23, on Windows.
The entry can go when the scripts close it themselves.

## Clicks do not reach the game behind an always-on-top window

**Symptom:** `tf3ctl.ps1` refuses a click and names a program, or a click has no effect on Windows.

**Cause:** an always-on-top window stays above the game although the game is in front, and a screenshot doesn't show it, because it holds only the game's own window.

**Avoid it:** close or move that window.

**Seen:** 2026-12-23, on Windows.
The entry stays as long as such windows exist.

## A screenshot holds the Discord window

**Symptom:** a picture of a test run shows the Discord window.

**Cause:** the window shows content that has nothing to do with the test.

**Avoid it:** never take screenshots of the Discord window, and check the presence text in the app's settings window instead, which shows what the app sends.

**Seen:** noted 2026-10-24.
The entry stays as long as the app is tested with Discord.
