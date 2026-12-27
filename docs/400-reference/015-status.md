---
title: Project status
type: architecture
summary: Where the project stands, and the known limits that are accepted.
audience: [agent, human]
last_reviewed: 2026-12-24
status: current
---

# Project status

The single place for where the project stands, its known limits and the work ahead.
Reference documents describe the current behaviour only; plans and open work live here.

## Current state

- The mod and the companion app are done on Windows and macOS and tested end to end with the game and Discord.
- App `0.1.1` and mod revision 1 are public: the app on GitHub, unsigned, and the mod on mod.io ([CHANGELOG.md](../../CHANGELOG.md)).
  What was checked for `0.1.1` is in [its record](../700-records/015-release-0-1-1.md).
- The app is built on .NET 11 GA.
- The macOS app is experimental and runs on Apple silicon with macOS 26 or later.
- The app's own texts in the 12 languages other than English are machine-translated and wait for a check by native speakers.

## Before the next release

- `VersionPrefix` in `companion/Directory.Build.props` is still `0.1.1`, and a released version can't be released again: raise it first.
- `CHANGELOG.md` gets a section for the new version, "not released yet" until its date is known.
- The [manual test](../500-operations/015-manual-test.md) runs with the zips that CI keeps from `main`, on Windows and on [a Mac with the game](../500-operations/045-manual-test-macos.md).

## Known limits

These are accepted as they are.

- The edge cases of the mod's hardening (NaN or infinity, a clock set back, a balance above 2^31, a failing date field, values of an unexpected type, a malformed configuration pair) were covered only by the Lua harnesses of the mod reviews, which were removed on 2026-11-30; they are in git history under `reviews/mod/` at commit `d7cfd74`, and none of the cases occurred in the game runs.
- Version `0.1.1` was released without a run with the game on macOS, because no Mac with the game was at hand (decided on 2026-12-24).
  What changed there since `0.1.0` and is unchecked: the lookup of the running game by its process ID and the notice of its end (`Process.TryGetProcessById`), the owner check of the game process, the game folder from Steam's library list ([Windows and macOS parity](035-platform-parity.md)), the app's own connection to Discord while the game runs, and the game's Update 1.
  What was checked on a Mac without the game is in [the release's record](../700-records/015-release-0-1-1.md#results).
  The [manual test on a Mac](../500-operations/045-manual-test-macos.md) covers the unchecked parts once the game is there.
- A real second Steam account with a log dated in the future is covered by unit tests only.
- The app wasn't run against a game with administrator rights on Windows: a game started as administrator hands over to Steam, which starts it again with normal rights, so only a Steam that runs as administrator gives such a game.
  The calls of the app's owner check (`OpenProcess` and `OpenProcessToken`) succeeded on an elevated game process (2026-12-24, [platform](companion/025-platform.md#process-owner-check)).
- Windows with UAC off, where the app should start without the warning and connect to Discord, wasn't tested.
- While a new game's map is generated (up to a minute) the app shows the main menu: the log has `Seed text:` there, but no line the app uses for Loading ([the game log](025-game-log.md#lines-that-matter)).

## To do

Each item becomes a GitHub issue with the `enhancement` label and its `area-` labels; until its issue exists, this list is where it is tracked.
When an issue is opened, its item here is replaced by a link to it.

- **Lua tests for the mod** (`area-mod`): turn the controls of the removed review harnesses (`reviews/mod/` at `d7cfd74`) into tests that run with every change of the mod, so its hardening keeps a check.
- **macOS universal build** (`area-macos`): `maccatalyst-arm64;maccatalyst-x64`, because macOS 26 still runs on some Intel Macs; only `maccatalyst-arm64` is built today.
- **Windows code signing** (`area-windows`): a code-signing certificate, so SmartScreen stops warning; then the README's SmartScreen section goes.
- **macOS signing and notarisation** (`area-macos`): an Apple Developer account (99 USD per year); then the README's "Open Anyway" steps go.
- **Translation checks** (`area-translations`): the app's own texts in 12 languages, the translocation text included (DeepL, 2026-10-20), checked by native speakers; each language ships once its check is done, independent of a release.
- **CI image** (`area-tools`): move macOS from the `xcode-27` preview image to a regular image once one has Xcode 27.2.
- **Mac Catalyst packs in local builds** (`area-tools`): `new-third-party-notices.ps1` looks for them only in the SDK's own folder, so a zip built with the Homebrew SDK, which keeps them in `~/.dotnet/packs`, leaves them out of its notices without a warning; the zips GitHub builds list them.
- **NuGet lock files** (`area-tools`): try `packages.lock.json` per platform, because the app's target framework depends on the operating system; check that a locked restore still allows `publish -r` and a rolled-forward SDK ([CI and releases](../500-operations/005-ci.md#release)).
- **CodeQL packs and SDK** (`area-tools`): raise the pinned CodeQL pack versions and `companion/global.json` from time to time; Dependabot updates the actions and the NuGet packages.
