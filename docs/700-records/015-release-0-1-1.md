---
title: 2026-12-24 Release 0.1.1
type: history
summary: What was checked for release 0.1.1 of 2026-12-24 on Windows and the Mac, and the published files.
audience: [agent, human]
last_reviewed: 2026-12-24
status: current
---

# 2026-12-24 Release 0.1.1

## Setup

- Windows 11 with the game (build 40464) and Discord; the app from the release zip that CI built from `main` at `61d0ef9`.
- macOS 27.3.1 on Apple silicon, without the game; a zip built there from `main` at `b8048b6` with Xcode 27.3 instead of the release's 27.2.
- The release was built from `ff64694`.
  Between these commits only documents, test-run scripts, workflows and the licence notices changed, not the app.

## What was done

- **2026-12-23, Windows, a local publish:** the app found the game, connected to Discord, and showed the main menu, the loading, the rank and date of a savegame, both kinds of pause and the build label.
- **Windows, the zip from CI:** the whole table of the [manual test](../500-operations/015-manual-test.md), by script and through UI Automation, and the start as administrator.
- **macOS:** the unit tests, the live Discord test, and the app's window and menu bar menu by hand.
- **Licence notices:** a check before the tag found packages without their own licence in `THIRD-PARTY-NOTICES.txt`; pull request #28 corrected it, and the notices in both zips from CI were read before the tag.
- **Release:** the tag `v0.1.1` was pushed and the Release workflow published the app at 17:25 UTC, on its third attempt, because GitHub had no macOS runner for the first two.

## Results

| Check | Result |
|---|---|
| Windows: presets, custom templates, preview, themes, store button, language switch, second start, return to the main menu, end of the game, Exit | pass |
| Windows: tray menu and its double-click, preset tooltips, a second line of 150 characters, Exit right after typing | pass |
| Windows: new game on a generated map with Tycoon and on a ready-made map with the sandbox mode, a campaign mission, the map editor, a savegame without the mod, closing the game's window | pass |
| Windows: Discord started as administrator (the app stays unconnected), a normal Discord (it connects), the app started as administrator (it warns and closes) | pass |
| Windows: a game with administrator rights | not checked: Steam starts the game again with normal rights |
| Windows with UAC off; the store button as a second Discord account sees it | not checked |
| macOS: unit tests, live Discord test, settings window with themes, presets, templates and the languages German, French and English, second start, menu bar menu, Exit right after typing | pass, with the local build |
| macOS: everything that needs the game, the app's own connection to Discord, Gatekeeper with a downloaded copy, Cmd+Q | not checked |
| Both published zips: checksums, release attestation, build provenance, the same notices as the zips from CI | pass |
| The published Windows app starts as `0.1.1` | pass |

## Follow-ups

- The [known limits](../400-reference/015-status.md#known-limits) and the [to-do list](https://github.com/Zagrthos/TF3-DRPC/issues) hold what is left.
