---
title: Build pitfalls
type: knowledge
summary: Traps of the build and the publish of the companion app, each with its cause and the way around it.
audience: [agent, human]
covers: [companion/Directory.Build.props, companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.App/Platforms/MacCatalyst/Info.plist]
last_reviewed: 2026-11-30
status: current
---

# Build pitfalls

Look here when a build or a publish of the app fails or gives a wrong result, or when an edit leaves strange files.
Problems of the set-up are in [set up a development machine](../200-development/005-setup.md#if-it-fails).

## A build fails with `MAUIR0001` on a locked icon file

**Symptom:** `MAUIR0001`, with a locked icon file.

**Cause:** the app or another build runs.

**Avoid it:** stop the app and build again.

**Seen:** noted 2026-10-24, .NET MAUI on .NET 11.
The entry can go when the message no longer appears with the app running.

## The macOS app of a publish is about 100 MB

**Symptom:** the `.app` of a publish holds `libcoreclr.dylib` and a 66 MB `TF3-DRPC.r2r.dylib` in `Contents/MonoBundle`.

**Cause:** a `dotnet build -c Release` put the CoreCLR app into `companion/artifacts/bin/Tf3Drpc.App/release_maccatalyst-arm64/`, and the publish keeps those files.

**Avoid it:** delete `release_maccatalyst-arm64` under `artifacts/bin`, `artifacts/obj` and `artifacts/publish` for `Tf3Drpc.App` before publishing, as [build-release.ps1](../../tools/build-release.ps1) does.

**Seen:** noted 2026-11-15 with the .NET 11 SDK.
The entry can go when a publish removes those files itself.

## The publish output holds an old `.pdb`

**Symptom:** a `.pdb` in the publish output of a Release build.

**Cause:** `DebugType` changed, and `artifacts/` keeps the old symbols.

**Avoid it:** delete `artifacts/bin/Tf3Drpc.App` and `artifacts/obj/Tf3Drpc.App` once.

**Seen:** noted 2026-11-11.
The entry can go when a publish removes the old symbols itself.

## The built `Info.plist` keeps old values

**Symptom:** the built `Contents/Info.plist` keeps old values (seen with `UIDeviceFamily`).

**Cause:** an incremental build keeps the cached manifest.

**Avoid it:** after changing [Platforms/MacCatalyst/Info.plist](../../companion/Tf3Drpc.App/Platforms/MacCatalyst/Info.plist), delete `artifacts/obj/Tf3Drpc.App/<config>_maccatalyst-arm64/*AppManifest*`, build, and check the built `Contents/Info.plist`.

**Seen:** noted 2026-10-24, .NET MAUI on .NET 11.
The entry can go when an incremental build picks up a changed `Info.plist`.

## A translation works in the tests and not in the published app

**Symptom:** a translation works in `dotnet test` but not in the published app.

**Cause:** ILC compiles only the satellite assemblies of NuGet packages.

**Avoid it:** the app project's `AddReferenceSatellitesToIlc` target adds those of project references, so check a new translation in the published exe ([Native AOT](../000-handbook/135-native-aot.md#translations)).

**Seen:** noted 2026-10-24, Native AOT on .NET 11.
The entry can go when ILC takes the satellite assemblies of project references by itself.

## A Windows project outside `companion/` does not restore on macOS

**Symptom:** the restore of a Windows project outside `companion/` fails on macOS.

**Cause:** `EnableWindowsTargeting` in [companion/Directory.Build.props](../../companion/Directory.Build.props) reaches only projects under `companion/`.

**Avoid it:** set `EnableWindowsTargeting` in that project itself.

**Seen:** noted 2026-10-24.
The entry can go when no Windows project can lie outside `companion/`.

## Touched files have LF line endings

**Symptom:** files that a tool touched have LF line endings.

**Cause:** `dotnet format` and `sed -i` in Git Bash write LF.

**Avoid it:** convert the touched files back to CRLF.

**Seen:** noted 2026-11-11, on Windows.
The entry can go when both tools keep the line endings of a file.

## C# source holds a byte order mark or a real line break

**Symptom:** an invisible byte order mark in C# source, or a real line break where `\n` was meant.

**Cause:** escapes written through a shell heredoc or some edit tools turn into the real character.

**Avoid it:** after such edits, check the touched files for control characters, U+FEFF after the first byte and zero-width characters; PowerShell single-quoted strings keep escapes literal.

**Seen:** noted 2026-10-24.
The entry can go when no tool in use turns an escape into a character.
