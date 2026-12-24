---
title: Project status
type: explanation
audience: [player, contributor, maintainer, agent]
area: [mod, app, docs]
last-reviewed: 2026-12-24
---

# Project status

The single place for where the project stands, its known limits and the work ahead.
Reference documents describe the current behaviour only; plans and open work live here.

## Current state

- The mod and the companion app are done on Windows and macOS and tested end to end with the game and Discord.
- The first release, app `0.1.0` and mod revision 1, is public: the app on GitHub, unsigned, and the mod on mod.io.
- The app is built on .NET 11 GA; the next release, app `0.1.1`, brings it to players ([CHANGELOG.md](../../CHANGELOG.md)).
- The macOS app is experimental and runs on Apple silicon with macOS 26 or later.
- The app's own texts in the 12 languages other than English are machine-translated and wait for a check by native speakers.

## Before the next release

`VersionPrefix` is `0.1.1` already, so the zips that CI keeps from `main` are the release candidates.
The changes since `0.1.0` (the .NET 11 adoption in pull request #11) were built and unit-tested on both platforms, but run with the game and Discord only on Windows.
The run of 2026-12-23 used a local publish and the game's Update 1 (build 40464): the app found the game, connected to Discord, and showed the main menu, the loading, the rank and date of a savegame, both kinds of pause and the build label.
The run of 2026-12-24 repeated this on Windows with the release zip from CI and build 40464, and added the settings window: every preset, the custom templates, the preview, the three themes, the store button, the switch of the language and back, the second start, the way back to the main menu, the end of the game and the Exit button.
The same day the rest of the manual test's table followed with that zip: the tray menu and its double-click, the preset tooltips, a second line of 150 characters, Exit right after typing, a new game on a generated map with Tycoon, one on a ready-made map with the sandbox mode, a campaign mission, the map editor, a savegame without the mod, and closing the game's window; every step showed what the table says.
Only the store button's view from a second Discord account wasn't checked.
The mod needed no change for Update 1; macOS hasn't been run with it yet.
`0.1.1` is tagged once these are done:

- [x] **Windows:** the [manual test](../50-testing/manual-test.md) with the release zip from CI, including the pickers, the preview and the custom templates (2026-12-24).
- [x] **Discord connection with the owner check on Windows:** with Discord started as administrator the app stays unconnected, with a normal Discord it connects, and "Run as administrator" shows the warning and closes the app (2026-12-24).
- [x] **Game process owner check on Windows:** the normal case works with the game (2026-12-23 and 2026-12-24); the elevated case is a [known limit](#known-limits).
- [x] The changelog's `0.1.1` heading carries the release date; when the tag is pushed on another day, the date changes with it.

## Known limits

These are accepted as they are.

- The edge cases of the mod's hardening (NaN or infinity, a clock set back, a balance above 2^31, a failing date field, values of an unexpected type, a malformed configuration pair) were covered only by the Lua harnesses of the mod reviews, which were removed on 2026-11-30; they are in git history under `reviews/mod/` at commit `d7cfd74`, and none of the cases occurred in the game runs.
- Version `0.1.1` is released without a run with the game on macOS, because no Mac with the game was at hand (decided on 2026-12-24).
  What changed there since `0.1.0` and is unchecked: the lookup of the running game by its process ID and the notice of its end (`Process.TryGetProcessById`), the owner check of the game process, the game folder from Steam's library list ([Windows and macOS parity](../40-reference/platform-parity.md)), the app's own connection to Discord while the game runs, and the game's Update 1.
  Checked there without the game on 2026-12-24, with a local build made with Xcode 27.3 instead of the release's 27.2: the unit tests, the live Discord test, which connects to the real Discord through `PipeOptions.CurrentUserOnly` ([Discord connection](../40-reference/companion/discord-connection.md#transport)), the settings window with its themes, presets, templates and the languages German, French and English, the second start, the menu bar menu, and Exit right after typing.
  The [manual test on a Mac](../50-testing/manual-test-macos.md) covers them once the game is there.
- A real second Steam account with a log dated in the future is covered by unit tests only.
- The app wasn't run against a game with administrator rights on Windows: a game started as administrator hands over to Steam, which starts it again with normal rights, so only a Steam that runs as administrator gives such a game.
  The calls of the app's owner check (`OpenProcess` and `OpenProcessToken`) succeeded on an elevated game process (2026-12-24, [platform](../40-reference/companion/platform.md#process-owner-check)).
- Windows with UAC off, where the app should start without the warning and connect to Discord, wasn't tested.
- While a new game's map is generated (up to a minute) the app shows the main menu: the log has `Seed text:` there, but no line the app uses for Loading ([the game log](../40-reference/game-log.md#lines-that-matter)).

## To do

Each item becomes a GitHub issue with the `enhancement` label and its `area-` labels; until its issue exists, this list is where it is tracked.
When an issue is opened, its item here is replaced by a link to it.

- **Lua tests for the mod** (`area-mod`): turn the controls of the removed review harnesses (`reviews/mod/` at `d7cfd74`) into tests that run with every change of the mod, so its hardening keeps a check.
- **macOS universal build** (`area-macos`): `maccatalyst-arm64;maccatalyst-x64`, because macOS 26 still runs on some Intel Macs; only `maccatalyst-arm64` is built today.
- **Windows code signing** (`area-windows`): a code-signing certificate, so SmartScreen stops warning; then the README's SmartScreen section goes.
- **macOS signing and notarisation** (`area-macos`): an Apple Developer account (99 USD per year); then the README's "Open Anyway" steps go.
- **Translation checks** (`area-translations`): the app's own texts in 12 languages, the translocation text included (DeepL, 2026-10-20), checked by native speakers; each language ships once its check is done, independent of a release.
- **CI image** (`area-tools`): move macOS from the `xcode-27` preview image to a regular image once one has Xcode 27.2.
- **NuGet lock files** (`area-tools`): try `packages.lock.json` per platform, because the app's target framework depends on the operating system; check that a locked restore still allows `publish -r` and a rolled-forward SDK ([CI and releases](../40-reference/ci-and-release.md#release)).
- **CodeQL packs and SDK** (`area-tools`): raise the pinned CodeQL pack versions and `companion/global.json` from time to time; Dependabot updates the actions and the NuGet packages.
