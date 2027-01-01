---
title: Calibrate the test-run scripts
type: runbook
summary: Measure the click points and the screen areas that the test scripts use, for a new screen size or after a game update moves the menus.
audience: [agent, human]
covers: [tools/test-run/calibration.psd1, tools/test-run/screen.ps1, tools/test-run/tf3ctl.ps1]
last_reviewed: 2026-12-23
status: current
---

# Calibrate the test-run scripts

How to measure the click points and screen check boxes of the [scripted test runs](065-scripted-runs.md) for another aspect ratio or UI scale, or after a game update moves the menus.
It writes a set into [calibration.psd1](../../tools/test-run/calibration.psd1).
Follow it from the top and skip no check.

**Last run:** 2026-10-24 on Windows and on the Mac with build 40425 of the game.

## Before you start

- Run the commands in a session of PowerShell 7.6 or later at the root of the repository.
- The game is running in BORDERLESS mode (macOS starts that way), on Windows with VSync on, with UI scale 100% and the language you will test in (the layout is the same in every language).
  `run-game.ps1 prepare`, with the game closed, sets the first two.
- You have a set of `calibration.psd1` under the key `<windows|macos>-<height>`, copied from `windows-720` or `macos-804`: the same keys with the same meaning, see the comments in the file.
  The height is what this prints with the game running:

  ```powershell
  ./tools/test-run/tf3ctl.ps1 size
  ```

Nothing here needs a clicked guess: every number is read off a saved screenshot.
`tf3ctl.ps1 shot` saves a picture 1280 px wide, which is what the numbers refer to, and `measure` and `classify` read it.

## Steps

1. Capture these screens, and name the pictures so that you know them again:

   - `main-bar.png`: main menu while a Mod Hub download runs, if you can arrange one; else skip it.
   - `main.png`: main menu, no download.
   - `load.png`: the Load Game screen with at least one save, once with the filter box clicked if the box looks different.
   - `loading.png`: the loading screen with "Start Game", if it shows one.
   - `game.png`: in game, menu closed.
   - `menu.png`: game menu open (Escape).
   - `quit.png`: game menu open and the Quit flyout open.
   - `editor-menu.png`: the map editor's menu, if you use it.
   - `photo.png`: photo mode, taken after clicking the eye icon by hand.

   Take every picture while the screen is showing it.
   The command brings the game to the front, so open the menus by hand or with `./tools/test-run/tf3ctl.ps1 key ESCAPE` first.

   ```powershell
   ./tools/test-run/tf3ctl.ps1 shot tools/test-run/artifacts/<name>.png
   ```

   **Expect:** pictures 1280 px wide, each with the screen that its name says.
   **Otherwise:** when every picture shows the same old frame or the start splash, see [known traps](../600-knowledge/015-known-traps.md).

2. Read the click points off the pictures: open one in an image viewer that shows the position of the cursor, or draw a selection (Preview shows its position and size), and read the centre of the thing to click.

   - `LoadGameTile` and `Exit` (and the settings gear) from `main.png`.
   - `Filter` and `SaveCard` (the first card's Load Game button) from `load.png`.
   - `StartGame` from `loading.png`.
   - `MenuButton` (bottom right) and `Eye` from `game.png`.
   - `Quit` from `menu.png`.
   - `ToDesktop` from `quit.png`.
   - `EditorQuit` and `EditorToDesktop` from `editor-menu.png`.

   The numbers are in the 1280 px picture, whatever the real resolution.
   Try a point before it goes into the file, with its parameter or on a harmless screen:

   ```powershell
   ./tools/test-run/run-game.ps1 quit -QuitPoint <x>,<y>
   ./tools/test-run/tf3ctl.ps1 click <x> <y>
   ```

   **Expect:** the point does what a click by hand does.
   **Otherwise:** read the centre again from the 1280 px picture.

3. Measure the boxes of the screen checks, which compare a few boxes with limits ([screen check entries](075-test-run-scripts.md#screen-check-entries)).
   Find the same elements as in the Windows picture (the game menu panels, the white icons, the download bar) in your picture and place each box inside a uniform area.

   ```powershell
   ./tools/test-run/tf3ctl.ps1 measure tools/test-run/artifacts/menu.png 300 223 100 24
   ```

   It prints the mean colour, the largest channel, the spread (largest minus smallest channel), the standard deviation and the number of bright pixels (every channel at least 200) of a box, with the same sampling as the checks (every second pixel).
   Measure the colour of a single pixel with a 1x1 box (`measure <png> 100 108 1 1`) for the download bar's track.

   **Expect:** each limit lies between the values of the screens that must match and the highest value of the screens that must not.
   **Otherwise:** move the box inside a uniform area and measure again.

4. Write the numbers into the new set of `calibration.psd1` in place of `$null`: a point is `@(x, y)`, and a screen check is a block like the Windows one, copied and changed.

   **Expect:** `classify` finds the set and reports no value that you wrote as not calibrated.
   **Otherwise:** check that the key of the set is `<windows|macos>-<height>` of your game.

5. With no game running, classify every picture:

   ```powershell
   ./tools/test-run/tf3ctl.ps1 classify tools/test-run/artifacts/<name>.png
   ```

   Then, with the game running, run `./tools/test-run/tf3ctl.ps1 state` in the main menu and in game, `run-game.ps1 load` and `quit`, and `tf3ctl.ps1 photo`.

   **Expect:** the answers of this table, and a run that starts, loads and quits without a warning about missing calibration.

   | Picture | `state` | `downloads` | `photo` |
   |---|---|---|---|
   | `main-bar.png` | `main-menu` | `True` | `False` |
   | `main.png`, `load.png` (a screen that is not the menu: `other`) | `main-menu` / `other` | `False` | `False` |
   | `game.png` | `other` | `False` | `False` |
   | `menu.png` | `game-menu` | `False` | `False` |
   | `quit.png` | `quit-flyout` | `False` | `False` |
   | `photo.png` | `other` | `False` | `True` |

   **Otherwise:** `classify <png> -Verbose` shows the numbers of every check, so adjust the box or the limit and repeat from step 3.

## Undo

Take the file back from Git, and put the game's settings back with the game closed:

```powershell
git restore tools/test-run/calibration.psd1
./tools/test-run/run-game.ps1 restore
```

"Nothing to restore" is right when `prepare` changed nothing and made no backup.

## Afterwards

- Keep the new set, and write in the pull request on which system and with which build of the game it was measured.
- Delete the screenshots that you don't need.
