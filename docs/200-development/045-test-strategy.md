---
title: Testing strategy
type: reference
summary: What is tested automatically, what needs a person, and how the tests of the companion app are built.
audience: [agent, human]
covers: [tests/Tf3Drpc.Core.Tests/Tf3Drpc.Core.Tests.csproj, docs/400-reference/log-samples/**]
last_reviewed: 2026-11-13
status: current
---

# Testing strategy

This page lists what is tested automatically and what needs a person.
What each kind of change is validated with, and what a pull request says about it, is in [validation of a change](../000-handbook/055-validation.md).

## Automated tests

- [Tf3Drpc.Core.Tests](../../tests/Tf3Drpc.Core.Tests/) uses xunit v3 on Microsoft.Testing.Platform and covers `Tf3Drpc.Core`, including the monitor's tick (`GameMonitor`).
- It sees the internal types of `Tf3Drpc.Core` through `InternalsVisibleTo`; the test classes stay public, as xunit needs (xUnit1000), and carry XML doc comments.
- A test method whose parameters use an internal type is `internal`; xunit v3 finds internal test methods in a public class.
- Test method names describe the behaviour in PascalCase without underscores (CA1707), for example `NotRunningAndClosingClearThePresence`.
- The tests can't reference the MAUI app, so logic that can be tested lives in `Tf3Drpc.Core`, the view model of the settings window included.
  The timer loop, the views and the code of each system stay in the app.
- Parser tests read the real log lines in [docs/400-reference/log-samples/](../400-reference/log-samples/); [.gitattributes](../../.gitattributes) keeps those files byte for byte, and they change only by copying real log output.
- A test that relies on Windows behaviour (`FileShare` locks, named pipes) starts with `Assert.SkipUnless(OperatingSystem.IsWindows(), "…")`.
- The live Discord test sets a test presence for 5 seconds; it runs only on request:

  ```sh
  TF3DRPC_DISCORD_LIVE=1 dotnet test TF3-DRPC.slnx -- --filter-method '*LiveDiscord*'
  ```

  In PowerShell, set `$env:TF3DRPC_DISCORD_LIVE = '1'` first.

## What needs a person

- The mod has no automated tests: it is tested in the game.
- The game, Discord and the MAUI app's timer loop and UI need a run with the game and the Discord desktop app: [test by hand on Windows](../500-operations/015-manual-test.md) and [on macOS](../500-operations/045-manual-test-macos.md), or driven by script ([scripted test runs](../500-operations/065-scripted-runs.md)).
