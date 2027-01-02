---
title: Repository map
type: reference
summary: What each folder of the repository holds, what to read before a change of a part, and where each fact of the project lives.
audience: [agent, human]
covers: [TF3-DRPC.slnx, tools/*.ps1, .luarc.json]
last_reviewed: 2026-12-27
status: current
---

# Repository map

This page lists what the folders of this repository hold and where the facts of the project live, and it completes the [handbook overview](000-overview.md).

## What the repository holds

| Path | What it is |
|---|---|
| [companion/](../../companion/) | The companion app: `Tf3Drpc.Core` with the logic and `Tf3Drpc.App` with the window for Windows and the Mac. The solution, [`global.json`](../../global.json) and the build files are at the root |
| [mod/zagrthos_drpc/](../../mod/zagrthos_drpc/) | The game mod in Lua. `_metadata/0.png` is its cover in the Mod Hub, and the pictures after it are its gallery, 1920 by 1080 |
| [assets/discord/](../../assets/discord/) | The pictures of the Discord application. `cover.png` is also the source of the app icon |
| [tools/](../../tools/) | `install-mod.ps1` links the mod into the game, `build-release.ps1` builds the zip of a release, and `New-ReleaseText.ps1` writes the text for GitHub and the Mod Hub |
| [tools/test-run/](../../tools/test-run/README.md) | The scripts that drive the game and the app in a test run |
| [scripts/](../../scripts/) | The [local check](../500-operations/030-local-check.md), the checks of the texts and the script for the [third-party notices](../500-operations/070-third-party-notices.md) |
| [src/CodeRules.Analyzers/](../../src/CodeRules.Analyzers/) | The [analysers](240-rul-analysers.md) for our C# rules |
| [src/SharedCode/](../../src/SharedCode/) | [Ready-made classes](540-ready-made-sources.md), of which `Tf3Drpc.Core` and its tests compile in single files |
| [tests/](../../tests/) | The tests of the app in `Tf3Drpc.Core.Tests/`, those of the mod in [`tests/mod/`](../../tests/mod/), and those of the scripts and the Git hooks |
| [docs/](../README.md) | The documents, and in [`docs/400-reference/log-samples/`](../400-reference/log-samples) real lines of the game log, most of them for the tests |
| [reviews/](../../reviews/README.md) | Reviews of the code with their evidence |
| [.github/](../../.github/) | The workflows, the issue forms, and the settings of Dependabot and CodeQL |
| [.githooks/](../../.githooks/) | The [Git hooks](../500-operations/050-hooks.md) |
| [.agents/skills/](../../.agents/skills/README.md) | The skills for coding agents |
| [.claude/skills/tf3-modding/](../../.claude/skills/tf3-modding/) | A copy of the [modding skill](045-git-workflow.md#the-modding-skill) that the makers of the game publish |

## What to read for the tasks of this project

| Files of the change | Read |
|---|---|
| `companion/**/*.cs` | [C# rules of this project](115-csharp.md), [Native AOT](135-native-aot.md), [architecture patterns](105-architecture-patterns.md), the general C# pages and the [architecture of the app](../400-reference/companion/015-architecture.md) |
| `companion/**/*.xaml` | [Interface rules](490-interface-rules.md), [MAUI rules](480-maui.md), [architecture patterns](105-architecture-patterns.md#the-look-of-each-system) and the [settings window](../400-reference/companion/065-settings-window.md) |
| `companion/**/*.resx` | [Texts of this project](155-texts-and-translations.md), [localisation](220-localisation.md) and [texts and languages](../400-reference/presence/015-texts-and-languages.md) |
| The presets, the templates or the settings in `Tf3Drpc.Core` | [Presets and templates](../400-reference/presence/005-presets-and-templates.md), the [settings file](../400-reference/companion/075-settings-file.md) and what the [guides for players](../300-guides/) say about them |
| Reading the log or the states in `Tf3Drpc.Core` | [The game log](../400-reference/025-game-log.md) and the [states](../400-reference/companion/085-states.md) |
| `companion/Tf3Drpc.Core/*/Discord/**` | [The connection to Discord](../400-reference/companion/095-discord-connection.md) |
| `companion/Tf3Drpc.App/Platforms/**` | [Platform](../400-reference/companion/025-platform.md), [Windows and Mac](../400-reference/035-platform-parity.md), [portable app](145-portable-app.md) and the [single instance](../400-reference/companion/055-single-instance.md) |
| Project and build files | [Build and publish](../200-development/025-build-and-publish.md), [build pitfalls](../600-knowledge/005-build-pitfalls.md) and [projects and build](../400-reference/companion/035-projects-and-build.md) |
| The tests of the app | [C# tests](270-csharp-tests.md) and the [test strategy](../200-development/045-test-strategy.md) |
| `mod/**` | [Lua rules](125-lua.md), [the mod](../400-reference/mod/005-mod.md), its [tests](../200-development/045-test-strategy.md#the-mod) and the skill `tf3-modding` |
| The status line, on either side | [The status line](../400-reference/mod/015-status-line.md) |
| `tools/test-run/**` | [Scripted runs](../500-operations/065-scripted-runs.md) and [calibration](../500-operations/055-calibration.md) |
| A workflow or a release | [CI and the workflows](../500-operations/005-ci.md) and [the releases](../500-operations/025-releases.md) |
| A new version of a dependency | [Review a dependency bump](../500-operations/035-review-a-dependency-bump.md) |
| Any change, before the pull request | [Validation](055-validation.md) |

## Where the facts of this project live

| Fact | Home |
|---|---|
| The version and how it is chosen | [The version scheme](../500-operations/025-releases.md#the-version-scheme) |
| Versions of the dependencies | [Directory.Packages.props](../../Directory.Packages.props), [Shared.Packages.props](../../Shared.Packages.props) for the analysers and most test packages, [global.json](../../global.json), and [what moves together](../400-reference/055-dependency-review.md#placement) |
| Code style and severities | [.editorconfig](../../.editorconfig) and the files that [the C# rules](115-csharp.md#analysers) name |
| What a player does with the app | The guides in [docs/300-guides/](../300-guides/), and the installation in the [readme](../../README.md#installation) |
| The systems that the app runs on | [Platform](../400-reference/companion/025-platform.md), and for players the [readme](../../README.md#requirements) |
| The state of the project and its known limits | [Status](../400-reference/015-status.md) |
| Open work | The [issues](https://github.com/Zagrthos/TF3-DRPC/issues) |
| The terms of the documents | [Glossary](../400-reference/005-glossary.md) |
