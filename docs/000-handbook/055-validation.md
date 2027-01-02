---
title: Validation of a change
type: rules
summary: What a change of the app, the mod, the documents or the tools is checked with, and what a pull request says about it.
audience: [agent, human]
covers: [TF3-DRPC.slnx]
last_reviewed: 2026-12-27
status: current
---

# Validation of a change

These rules say what proves a change here, next to what the [local check](../500-operations/030-local-check.md) runs.
What the tests cover is in the [test strategy](../200-development/045-test-strategy.md).

| Change | Validation |
|---|---|
| The companion app | A build in Debug and in Release and the tests, without a new warning. A publish with Native AOT when packages, project files, XAML, JSON or calls of the system change. A run with the game and Discord when the behaviour changes |
| The mod | A run in the game, its [tests](../200-development/045-test-strategy.md#the-mod), and no problem reported by the Lua language server ([work on the mod](../200-development/035-mod-development.md)) |
| A text of the app | The settings window in German and Russian, because their texts are the longest |
| The scripts in [`tools/test-run/`](../../tools/test-run) | A [scripted run](../500-operations/065-scripted-runs.md) with the game |
| Documents | The checks of the texts ([documentation pass](030-documentation.md#after-every-change)) |

1. **A change adds no warning of the build, the analysers, the trimming or Native AOT,** because the known ones are few enough to read, and a new one would hide among many.
2. **The publish is checked on the system that the change is for,** because the code of the other one is not compiled.
3. **The pull request says under *Validation* what ran, on which system and with which build of the game, and what was not checked,** such as the other system or a mode of the game, because most reviewers have only one of the two systems.
4. **It also says which steps of the [test by hand](../500-operations/015-manual-test.md) were done,** because no test covers the game, Discord and the window together.
