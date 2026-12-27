---
title: Project status
type: reference
summary: Where the project stands, and the known limits that are accepted.
audience: [agent, human]
last_reviewed: 2026-12-24
status: current
---

# Project status

This page lists where the project stands and which limits are known and accepted.
Open work is tracked in the [issues](https://github.com/Zagrthos/TF3-DRPC/issues) of the repository.

## Current state

- The mod and the companion app are done on Windows and macOS and tested end to end with the game and Discord.
- App `0.1.1` and mod revision 1 are public: the app on GitHub, [unsigned](companion/025-platform.md#release-zip), and the mod on mod.io ([CHANGELOG.md](../../CHANGELOG.md)).
  What was checked for `0.1.1` is in [its record](../700-records/015-release-0-1-1.md).
- The app is built on .NET 11 GA.
- The macOS app is experimental and runs on Apple silicon with macOS 26 or later.
- The app's own texts in the 12 languages other than English are machine-translated and wait for a check by native speakers.

## Known limits

These are accepted as they are.

- The edge cases of the mod's hardening (NaN or infinity, a clock set back, a balance above 2^31, a failing date field, values of an unexpected type, a malformed configuration pair) were covered only by the Lua harnesses of the mod reviews, which were removed on 2026-11-30; they are in git history under `reviews/mod/` at commit `d7cfd74`, and none of the cases occurred in the game runs.
- Version `0.1.1` was released on 2026-12-24 without a run with the game on macOS, because no Mac with the game was at hand.
  What changed there since `0.1.0` and is unchecked: the lookup of the running game by its process ID and the notice of its end (`Process.TryGetProcessById`), the owner check of the game process, the game folder from Steam's library list ([Windows and macOS parity](035-platform-parity.md)), the app's own connection to Discord while the game runs, and the game's Update 1.
  What was checked on a Mac without the game is in [the release's record](../700-records/015-release-0-1-1.md#results).
  The [manual test on a Mac](../500-operations/045-manual-test-macos.md) covers the unchecked parts once the game is there.
- A real second Steam account with a log dated in the future is covered by unit tests only.
- The app wasn't run against a game with administrator rights on Windows: a game started as administrator hands over to Steam, which starts it again with normal rights, so only a Steam that runs as administrator gives such a game.
  The calls of the app's owner check (`OpenProcess` and `OpenProcessToken`) succeeded on an elevated game process (2026-12-24, [platform](companion/025-platform.md#process-owner-check)).
- Windows with UAC off, where the app should start without the warning and connect to Discord, wasn't tested.
- While a new game's map is generated (up to a minute) the app shows the main menu: the log has `Seed text:` there, but no line the app uses for Loading ([the game log](025-game-log.md#lines-that-matter)).
