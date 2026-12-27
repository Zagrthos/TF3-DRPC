---
title: Companion app platform
type: reference
summary: The targets, the release zip, the icons, the project settings of the Mac and the check of the game process.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.App/Platforms/**, companion/Tf3Drpc.App/Resources/Tray/**]
last_reviewed: 2026-12-24
status: current
---

# Companion app platform

The targets, the platform features and the icons of the [companion app](005-overview.md); the window is in [settings window](065-settings-window.md), the second start in [single instance](055-single-instance.md).
What differs between Windows and macOS, and what is decided for each difference, is in [Windows and macOS parity](../035-platform-parity.md).

## Targets

.NET 11 GA with the MAUI workload (MAUI `11.0.0`).

| | Windows | macOS |
|---|---|---|
| Target | WinUI 3, `net11.0-windows10.0.19041.0` | Mac Catalyst, `net11.0-maccatalyst` |
| Native AOT | `PublishAot` with `UseOptimizedPublish=false` (the optimised publish skips `PrepareForRun`, where the Windows App SDK's MSIX tooling writes the `.pri` of an unpackaged app, and fails with `MSB3030`; generating the `.pri` explicitly fills `bin/` again, so it saves nothing); works, one known MAUI trim warning and 20 informational ILC messages about the left-out WebView2 (see [Native AOT](../../000-handbook/135-native-aot.md)) | `PublishAot`, `RuntimeIdentifier` `maccatalyst-arm64`, `NoDSymUtil` (no `.dSYM`); works, one informational ILC message about `UIKit.NSLayoutAnchor`1` |
| Tray / menu bar | no MAUI API; WinUIEx's `TrayIcon` with a WinUI `MenuFlyout` (no AOT or trim warnings) | no MAUI or UIKit API; AppKit's `NSStatusItem` through the Objective-C runtime, as `Drastic.Tray` does |
| Minimum OS | Windows 10 2004 (`SupportedOSPlatformVersion` 10.0.19041.0) | macOS 26 (`SupportedOSPlatformVersion` 26.0) |
| Shipped as | portable zip: unpackaged, self-contained (`WindowsPackageType=None`, `WindowsAppSDKSelfContained=true`); not code-signed, so SmartScreen warns at the first start | portable zip with the `.app`, not signed or notarised, so Gatekeeper stops the first start; never through the Mac App Store |
| Built on | Windows | a Mac with Xcode 27.2, the version the .NET 11 Mac Catalyst SDK requires |

- **Native AOT rules:** see [Native AOT](../../000-handbook/135-native-aot.md).
- **Window:** [settings window](065-settings-window.md).
- **One instance:** [single instance](055-single-instance.md).

## Administrator rights

The app needs no administrator rights, and on Windows the owner check of the Discord pipe compares the elevation too, so an app elevated on its own would not reach a normal Discord ([Discord connection](095-discord-connection.md#transport)).

- **Windows:** `AdministratorUtils.ExitIfRunningAsAdministrator` runs first in the constructor of `WinUIApplication`.
  When the token's elevation type is `TokenElevationTypeFull`, the token of "Run as administrator" under UAC, it shows the text `RunningWithAdministratorRights` in the system's language in a `MessageBoxW` and ends the process.
  The default type, which every program has with UAC off or on the built-in Administrator account, passes: Discord then has full rights too, so the owner check still matches, and blocking would lock these players out.
- **macOS:** `Program.Main` refuses root (`Environment.IsPrivilegedProcess`): it writes the same text to standard error and returns before UIKit starts, because there is no window yet to show it in.

## Release zip

`tools/build-release.ps1` builds the zip of the platform it runs on ([build and publish](../../200-development/025-build-and-publish.md#steps)), and CI publishes both ([CI and releases](../../500-operations/005-ci.md#release)).
Each zip holds `LICENSE.txt` (the MIT licence of this project) and `THIRD-PARTY-NOTICES.txt` next to the exe or the `.app`.
`tools/new-third-party-notices.ps1` generates the notices at build time from the publish's restore output (`project.assets.json`): the licence of every package and runtime pack of the target and the notices files they ship, so they follow the package versions.
A package that only links to its licence has the text in `tools/licences/packages/`.
The first release ([decision 0024](../../70-decisions/0024-first-release-unsigned.md)) is unsigned on both platforms.

## Icons

App and tray icons are made from `assets/discord/cover.png`.
The tray icon is a committed multi-size `Tf3Drpc.App/Resources/Tray/tray.ico` (16–64 px), the menu bar icon on macOS a committed `Tray/tray.png` (36 px for 18 points), bundled as `tray.png`.
The window's title bar takes the one of its platform (`OnPlatform`).

## Process owner check

`GameProcessService` takes the first process called `TransportFever3` that belongs to the current user, through `PlatformProcessOwnerUtils.IsOwnedByCurrentUser(Process)` (alias in `PlatformServices.cs`); any failure counts as "not owned".
A process of another account can have the name too, and its start time would stay unreadable, which is what keeps the previous session's log out ([decision 0019](../../70-decisions/0019-ignore-log-lines-from-before-the-game-started.md)).
A process that cannot be read for its start time or path is still accepted when it is the user's.

- **Windows** (`Platforms/Windows/ProcessOwnerUtils.cs`): `OpenProcess` with `PROCESS_QUERY_LIMITED_INFORMATION` and `OpenProcessToken` with `TOKEN_QUERY` through `[LibraryImport]`, then the token's user as `WindowsIdentity.User` against the user of `WindowsIdentity.GetCurrent()`.
  A process of another account normally fails at `OpenProcess` or `OpenProcessToken`.
- **macOS** (`Platforms/MacCatalyst/ProcessOwnerUtils.cs`): `proc_pidinfo` with `PROC_PIDTBSDINFO` from libSystem, whose `pbi_uid` (the effective user ID) is compared with `geteuid()`.
  The effective ID is the one the process acts with, so a process with the user's real ID but another effective ID does not count.

`AllowUnsafeBlocks` is on in both platform groups of the project file, because `[LibraryImport]` needs it.

## Game folder

Each path service (`WindowsPathService`, `MacPathService`) gives the shared `PathServiceBase` the Steam folder and the rule for comparing paths: `OrdinalIgnoreCase` on Windows, `Ordinal` on macOS.
The base class finds the game folder from Steam's library list ([the game log](../025-game-log.md#finding-the-game-and-its-log)).

## Menu bar (macOS)

`MacTrayService` creates the `NSStatusItem`, its menu and a small Objective-C target object for the menu actions through `ObjCRuntimeUtils` (`objc_msgSend` through `[LibraryImport]`, one declaration per signature).
The menu matches the Windows tray.

## macOS project settings

- `LSUIElement=true` (no Dock icon) as an `AppManifestEntry` item in the project file.
- No App Sandbox: the template's `Platforms/MacCatalyst/Entitlements.plist` enables it, so the entry is removed (see [the game log](../025-game-log.md#finding-the-game-and-its-log)).
- The UIKit scene lifecycle, which the Xcode 27 SDKs require and the MAUI templates include.

## .NET 11 MAUI features we use

| Feature | Use |
|---|---|
| Native AOT as opt-in for publishing (CoreCLR otherwise) | `PublishAot` for releases |
| XAML source generation (`MauiXamlInflator=SourceGen`) | AOT-safe XAML with lazy resource dictionaries; every binding is compiled (`XC0022`–`XC0025` are errors) |
| Implicit XAML namespaces | the root elements leave out the default `xmlns` and `xmlns:x` declarations |
| `OnAppInstanceActivated` / `AppInstance` | single instance on Windows |
| `AppManifestEntry` items | `LSUIElement` |
