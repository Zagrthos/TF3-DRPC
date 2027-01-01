---
title: Build and publish
type: guide
summary: Build, test and publish the companion app, and build the release zip.
audience: [agent, human]
covers: [TF3-DRPC.slnx, Directory.Build.props, companion/Tf3Drpc.App/Tf3Drpc.App.csproj, tools/build-release.ps1]
last_reviewed: 2026-11-30
status: current
---

# Build and publish

How to build, test and publish the companion app, and build a release zip.
The `dotnet` commands run at the root of the repository, where [`global.json`](../../global.json) and the solution are.

## Before you start

The machine is set up as in [set up a development machine](005-setup.md).

## Steps

### Build and test

```sh
dotnet build TF3-DRPC.slnx
dotnet build TF3-DRPC.slnx -c Release
dotnet test TF3-DRPC.slnx
```

The build reports no new warning.

### Publish with Native AOT

Publish for the platform you are on:

```sh
# Windows
dotnet publish companion/Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r win-x64
# macOS
dotnet publish companion/Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r maccatalyst-arm64
```

Only the publish shows every trim and AOT warning, each on its own; it adds none ([Native AOT](../000-handbook/135-native-aot.md#warnings-of-the-publish)).
The Windows output is in `artifacts/publish/Tf3Drpc.App/release_win-x64/`.
The macOS `.app` is in `artifacts/bin/Tf3Drpc.App/release_maccatalyst-arm64/`, and a `.pkg` in `artifacts/publish/`.

### Start the published app

Copy it outside the repository first, because on Windows the app writes its `DATA` folder next to itself, and on the Mac it takes over and deletes a `DATA` folder that it finds beside the `.app`.

### Build the release zip

[build-release.ps1](../../tools/build-release.ps1) runs the tests and the Native AOT publish, and zips the result into `artifacts/`:

```sh
pwsh ./tools/build-release.ps1
```

`-SkipTests` leaves the tests out, right after a full test run.
CI runs the same script ([CI and releases](../500-operations/005-ci.md)).

## Check the result

The app builds in Debug and Release, passes the tests and the analysers, and publishes without a new warning.
What else a change needs is in [validation of a change](../000-handbook/055-validation.md).

## If it fails

The known traps of the build are in [build pitfalls](../600-knowledge/005-build-pitfalls.md).
