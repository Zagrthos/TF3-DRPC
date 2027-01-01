---
title: Test by hand on macOS
type: reference
summary: What differs on the Mac when the app is tested by hand.
audience: [agent, human]
covers: [tools/install-mod.ps1, tools/test-run/tf3mac.swift, companion/Tf3Drpc.App/Tf3Drpc.App.csproj]
last_reviewed: 2026-12-28
status: current
---

# Test by hand on macOS

This page lists what differs from [test by hand on Windows](015-manual-test.md) when you test on a Mac.
Every one of [its steps](015-manual-test.md#steps) applies on macOS, run on macOS 27 with the Native AOT publish, except the double-click on the tray icon (see [what differs](#what-differs)).
Last checked on the Mac on 2026-10-24 with build 40425 of the game.

## What differs

- [install-mod.ps1](../../tools/install-mod.ps1) runs under `pwsh` and makes a symbolic link.
  The game's user data and log are at the same place under `~/Library/Application Support/Steam` ([the game log](../400-reference/025-game-log.md#finding-the-game-and-its-log)).
- Publish with `-r maccatalyst-arm64`; the bundle `TF3-DRPC.app` is in `artifacts/bin/Tf3Drpc.App/release_maccatalyst-arm64/`.
  Copy it outside the repository and start it there.
  It writes its settings and logs into `~/Library/Application Support/com.zagrthos.tf3drpc/`, so move that folder away before a test of a first start and put it back afterwards.
- A copy that carries the quarantine flag (a download) is started from a hidden read-only copy (App Translocation): it saves its settings as usual, and takes over no `DATA` folder until it has been moved once with Finder.
  An unsigned or ad-hoc-signed download is first stopped by Gatekeeper ("Open Anyway" in Privacy & Security).
- The tray is the menu bar icon, with the same menu and "Open Data Folder", which opens the data folder in Finder.
  A click or a double-click on it opens the menu, as for any menu bar icon; the settings window opens with "Settings…" there.
  A second start hands over to the running app, which shows its settings window.
  Cmd+Q in the settings window quits like Exit; Cmd+W only hides it, like the close button.
- While the settings window is open the app is in the Dock and in Cmd+Tab, and a click on the Dock icon brings the window back from behind another app.
  When the window is closed, the Dock icon goes away and the menu bar icon stays.
  The menu at the top is that of TF3-DRPC as soon as the window opens, with "Settings…" and also with a second start of the app.
- The preset tooltips appear when the pointer rests on an entry of the open "Status appearance" menu, beside the menu.
  The menu is a window of its own, so capture the screen region; find the entry's frame through the Accessibility API (its `AXMenuItem`).
- The theme follows the macOS appearance (System Settings → Appearance) with "Same as the system"; with "Light mode" or "Dark mode" the native title bar has to match the page.
- The store button setting is a sliding switch, not a check box, and no grey box stands around it while it is off.
- "Increase contrast" (System Settings → Accessibility → Display) takes the place of the contrast theme: turned on and off while the window is open, the page changes at once, in light and in dark mode, to black or white backgrounds with strong borders.
  Start the app once with it on, and the window has these colours from the start.
- The screen reader is VoiceOver (Cmd+F5): it reads each control's name, and each button's name once.
  VO+Cmd+H jumps between the headings.
  With the data folder unwritable (`chmod u-w` on it, and `chmod u+w` afterwards), it reads the warning once when the window opens.
- The keyboard check needs "Keyboard navigation" on (System Settings → Keyboard), and then Tab reaches the pickers, the fields, the switch and the buttons.
- The menu "Services", "Hide" and the system's other menu items are in the language of the Mac when the app has that language.
- The game runs in a full-screen Space of its own.
  The settings window opens over it and stays in front until it is closed, so close it before you send input to the game by script (`tf3ctl.ps1` refuses input while another window is in front).
- "Close the game window" is Cmd+Q in the game: it logs `Quit requested` and the game stays in its menu, as on Windows.
- The [test-run scripts](075-test-run-scripts.md) cover only the game on macOS (`ui-tests.ps1`, `game-tests.ps1`, `hovershot.ps1` and `apptext.ps1` are Windows only).
  On macOS the window can be driven through the Accessibility API instead: System Events for the menu bar menu (`click menu bar item 1 of menu bar 2` of process "TF3-DRPC"), and the window's controls by their positions, which change when the preview's height changes, so look them up again after each change.
  [tf3mac](../../tools/test-run/tf3mac.swift) clicks and types there; the status line is the window's first static text.

## The take-over of the old folder

Do this when a change affects the data folder.
It was not done on a Mac yet.

1. Exit the app and move `~/Library/Application Support/com.zagrthos.tf3drpc/` away.
2. Put a `DATA` folder with a `settings.json` of another language and a log of an earlier day beside the copy of the `.app`, open that folder once in Finder, and start the app.

   **Expect:** the app has that language, both files are in the data folder, the `DATA` folder is gone, and the app log says that it was moved.
   **Otherwise:** look in the app log for the warning about the old folder.

3. Choose "Open Data Folder" in the menu bar menu.

   **Expect:** Finder shows the data folder.
4. Exit the app, delete the data folder of the test and put back the one that you moved away.

## The game scripts on a Mac

The game scripts run on a Mac (macOS 27, build 40425) with the measured set `macos-804`: `run-game.ps1 start`, `load -SaveName`, `quit` (from the game and from the Quit flyout), `tf3ctl.ps1 state` on every screen and `tf3ctl.ps1 photo`.
The screen checks find each screen.
The download bar isn't measured, because no Mod Hub download ran.
