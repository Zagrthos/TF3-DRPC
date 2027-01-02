---
title: Dependency review
type: reference
summary: The facts of this project for the review of a dependency release, namely what it covers, where versions are pinned, what the project lacks and the known workarounds.
audience: [agent, human]
covers: [Directory.Packages.props, Shared.Packages.props, global.json, scripts/tool-pins*.json, .github/workflows/**, .github/codeql/codeql-config.yml, .github/dependabot.yml]
last_reviewed: 2026-12-27
status: current
---

# Dependency review

This is the profile of this repository for the skill [review-dependency-release](../../.agents/skills/review-dependency-release/SKILL.md).
It holds the facts, the skill holds the method, and the commands and steps are in the [runbook](../500-operations/035-review-a-dependency-bump.md).

## Scope

The skill covers every dependency whose version is pinned in the repository, wherever [Placement](#placement) says it is pinned.

What goes through another flow:

| Dependency | Flow |
|---|---|
| A new major version of .NET, which brings a new MAUI | A task of its own |
| A new minor or major version of a package | A task of its own ([dependencies](../000-handbook/010-working-rules.md#dependencies)) |
| A new build of the game | The [manual test](../500-operations/015-manual-test.md), after the update of the modding skill |
| The skill `tf3-modding` | [The modding skill](../000-handbook/045-git-workflow.md#the-modding-skill) |

Read [AGENTS.md](../../AGENTS.md) first, then [Native AOT](../000-handbook/135-native-aot.md) and the [build pitfalls](../600-knowledge/005-build-pitfalls.md), because a new version breaks the published app more often than the build.

## Placement

| Kind | Where | Moves together with |
|---|---|---|
| A NuGet package | [`Directory.Packages.props`](../../Directory.Packages.props) | The packages of the same release |
| The analysers and the test packages of [Shared.Packages.props](../../Shared.Packages.props) | That file, whose next version brings the new ones | The `Roslynator` packages with each other |
| The parts of the Windows App SDK that the app leaves out | `Directory.Packages.props` | The Windows App SDK that MAUI brings. The app names them only to exclude their files |
| The .NET SDK and its workloads | [`global.json`](../../global.json), with `version` and `workloadVersion` | Each other, and the version of Xcode that the Mac workload needs |
| MAUI | The workload set in `global.json`, through `$(MauiVersion)` | The .NET SDK |
| Xcode | The runner image and the step that selects it in the workflows | The Mac workload |
| The CodeQL packs | [`.github/codeql/codeql-config.yml`](../../.github/codeql/codeql-config.yml) | Nothing |
| A tool of the checks | [`scripts/tool-pins.json`](../../scripts/tool-pins.json) and [`scripts/tool-pins-project.json`](../../scripts/tool-pins-project.json) | The hash of each platform, or of the package of a PowerShell module, which `Update-ToolPin.ps1` writes with the version |
| An action | A full commit SHA in the workflow with its version in a comment | Nothing, or the tool that it brings |

Dependabot opens grouped pull requests each week: one for the actions, and one each for the patch and the minor versions of the NuGet packages.
It also opens one for the SDK in `global.json`, which raises the workload set in the same file too.
The workload set `11.0.101.2` needs Xcode 27.3, so a newer set waits until the workflows select that version.
The CodeQL packs and the tools of the checks are raised by hand.
A package with a known vulnerability fails each restore, because the audit of NuGet is an error here.

## What this repository does not have

An item that needs one of these does not apply, however convenient.

| Not here | Because |
|---|---|
| Reflection, code that is generated at run time, and a JIT | The published app is compiled ahead of time ([Native AOT](../000-handbook/135-native-aot.md)) |
| A server, a database and requests to the internet | The app reads a file and talks to Discord on the same computer |
| A web view, AI, search and widgets | The app excludes these parts of the framework, because they add about 43 MB |
| An installer, a package for a store and a signature | The app is a folder that a player extracts ([portable app](../000-handbook/145-portable-app.md)) |
| Linux, Android, iOS and Macs with an Intel processor | The app runs on Windows x64 and on Macs with Apple silicon ([platform](companion/025-platform.md)) |

## Workarounds

The commands that find the workarounds are in the [runbook](../500-operations/035-review-a-dependency-bump.md#workarounds).
All of these are targets in [`companion/Tf3Drpc.App/Tf3Drpc.App.csproj`](../../companion/Tf3Drpc.App/Tf3Drpc.App.csproj).

| Workaround | Where | Removal condition |
|---|---|---|
| Six packages are named only to exclude their files | The Windows packages of the project | MAUI and the Windows App SDK no longer bring them |
| The language files of the framework for other languages are removed from the publish | `RemoveUnusedMuiFromPublish` | `SatelliteResourceLanguages` filters the `.mui` files too |
| The tile images are removed from the output | `RemoveWindowsTileImages` | MAUI makes no tiles for an app without a package |
| The translations of our own projects are given to the compiler | `AddReferenceSatellitesToIlc` | The AOT compiler takes the satellite assemblies of project references by itself |
| A source file of the Windows App SDK is declared as generated code | `MarkWindowsAppSdkSourcesAsGenerated` | The Windows App SDK marks the file itself |

## Notes

What earlier reviews taught about a dependency.

| Dependency | Notes |
|---|---|
| MAUI, the Windows App SDK and the AOT compiler | [Build pitfalls](../600-knowledge/005-build-pitfalls.md) |
| The game and its functions for mods | [Known traps](../600-knowledge/015-known-traps.md) |
