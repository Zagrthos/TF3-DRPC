---
title: Set up a development machine
type: guide
summary: Set up a machine for work on the companion app and the mod.
audience: [agent, human]
covers: [companion/global.json, companion/nuget.config]
last_reviewed: 2026-11-13
status: current
---

# Set up a development machine

What to install before you build the app, work on the mod or run the scripts.
A Mac needs the extra steps in [set up a Mac](015-setup-macos.md).

## Before you start

| For | You need |
|---|---|
| The companion app | the .NET SDK and MAUI workload set pinned in [companion/global.json](../../companion/global.json) (.NET 11) |
| Building on Windows | Windows 10 version 2004 or later |
| Building on macOS | macOS 26 or later, Xcode 27.2, and the `maui-maccatalyst` workload |
| The mod | Transport Fever 3; optionally the [Lua language server](https://luals.github.io/) |
| The scripts in [tools/](../../tools/) and [scripts/](../../scripts/) | PowerShell 7.6 or later (`pwsh`) |
| Manual tests | Transport Fever 3 on Steam and the Discord desktop app |
| Scripted test runs | additionally WinApp CLI 0.7 on Windows |

A Windows machine builds only the Windows app and a Mac only the macOS app, so a pull request names the platform it couldn't check.

## Steps

### Install the .NET SDK

Install the .NET SDK whose version is `sdk.version` in `companion/global.json`.
`dotnet --version` in `companion/` prints that version.

### Install the pinned workload set

Do this once per machine, and again whenever `global.json` moves the workload set or the SDK is reinstalled.
Run it from a folder outside the repository, with `sdk.workloadVersion` from `global.json` as the version:

```sh
cd ~
dotnet workload update --version <workload version>
```

Inside `companion/`, `dotnet workload` refuses `--version`, because `global.json` already pins one.
Visual Studio keeps its own older manifests, so its updates don't do this.
`dotnet workload list` then shows the `maui` workloads.

### Build once to check the setup

Follow [build and publish](025-build-and-publish.md).

## If it fails

| Symptom | Fix |
|---|---|
| Every project fails restore with "workload version … not found", and C# Dev Kit shows "Failed to restore NuGet packages for the solution" | The workload set is missing or out of date, often after a new or reinstalled SDK: [install it](#install-the-pinned-workload-set) with the version from `global.json`, then reload the VS Code window. |
| `dotnet workload update --version` says a version is already set in `global.json` | It ran inside `companion/`: run it from a folder outside the repository. |
| C# Dev Kit keeps restoring a project that was removed | Dev Kit opened at the repository root caches its own solution in VS Code's `workspaceStorage/<id>/ms-dotnettools.csdevkit/`; delete that `.sln` and reload the window. |
