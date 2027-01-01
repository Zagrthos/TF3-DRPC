---
title: Companion app platform
type: reference
summary: The targets, the release zip, the icons, the project settings of the Mac and the check of the game process.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.App/Platforms/**, companion/Tf3Drpc.App/Resources/Tray/**, tools/build-release.ps1]
last_reviewed: 2026-12-27
status: current
---

# Companion app platform

The targets, the platform features and the icons of the [companion app](005-overview.md), and why they are so; the window is in [settings window](065-settings-window.md), the second start in [single instance](055-single-instance.md).
What differs between Windows and macOS, and what holds for each difference, is in [Windows and macOS parity](../035-platform-parity.md).

## Targets

.NET 11 GA with the MAUI workload (MAUI `11.0.0`).

| | Windows | macOS |
|---|---|---|
| Target | WinUI 3, `net11.0-windows10.0.19041.0` | Mac Catalyst, `net11.0-maccatalyst` |
| Native AOT | `PublishAot` with `UseOptimizedPublish=false` (the optimised publish skips `PrepareForRun`, where the Windows App SDK's MSIX tooling writes the `.pri` of an unpackaged app, and fails with `MSB3030`; generating the `.pri` explicitly fills `bin/` again, so it saves nothing); works, one known MAUI trim warning and 20 informational ILC messages about the left-out WebView2 (see [Native AOT](../../000-handbook/135-native-aot.md)) | `PublishAot`, `RuntimeIdentifier` `maccatalyst-arm64`, `NoDSymUtil` (no `.dSYM`); works, one informational ILC message about ``UIKit.NSLayoutAnchor`1`` |
| Tray / menu bar | no MAUI API; WinUIEx's `TrayIcon` with a WinUI `MenuFlyout` (no AOT or trim warnings) | no MAUI or UIKit API; AppKit's `NSStatusItem` through the Objective-C runtime, as `Drastic.Tray` does |
| Minimum OS | Windows 10 2004 (`SupportedOSPlatformVersion` 10.0.19041.0) | macOS 26 (`SupportedOSPlatformVersion` 26.0) |
| Shipped as | portable zip: unpackaged, self-contained (`WindowsPackageType=None`, `WindowsAppSDKSelfContained=true`); not code-signed, so SmartScreen warns at the first start | portable zip with the `.app`, signed only ad hoc and not notarised, so Gatekeeper stops the first start; never through the Mac App Store |
| Built on | Windows | a Mac with Xcode 27.2, the version the .NET 11 Mac Catalyst SDK requires |

- **Native AOT rules:** see [Native AOT](../../000-handbook/135-native-aot.md).
- **Window:** [settings window](065-settings-window.md).
- **One instance:** [single instance](055-single-instance.md).

## Administrator rights

The app needs no administrator rights, and on Windows the owner check of the Discord pipe compares the elevation too, so an app elevated on its own would not reach a normal Discord ([Discord connection](095-discord-connection.md#transport)).

- **Windows:** `ExitIfRunningAsAdministrator` of [AdministratorUtils](../../../companion/Tf3Drpc.App/Platforms/Windows/AdministratorUtils.cs) runs first in the constructor of `WinUIApplication`.
  When the token's elevation type is `TokenElevationTypeFull`, the token of "Run as administrator" under UAC, it shows the text `RunningWithAdministratorRights` in the system's language in a `MessageBoxW` and ends the process.
  The default type, which every program has with UAC off or on the built-in Administrator account, passes: Discord then has full rights too, so the owner check still matches, and blocking would lock these players out.
- **macOS:** `Main` in [Program.cs](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/Program.cs) refuses root (`Environment.IsPrivilegedProcess`): it writes the same text to standard error and returns before UIKit starts, because there is no window yet to show it in.

## Release zip

[build-release.ps1](../../../tools/build-release.ps1) builds the zip of the platform it runs on ([build and publish](../../200-development/025-build-and-publish.md#steps)), and CI publishes both ([CI and releases](../../500-operations/025-releases.md)).
Each zip holds `LICENSE.txt` (the MIT licence of this project) and `THIRD-PARTY-NOTICES.txt` next to the exe or the `.app`.
[New-ThirdPartyNotice.ps1](../../../scripts/New-ThirdPartyNotice.ps1) writes the notices at build time from the restore output of the publish ([third-party notices](../../500-operations/070-third-party-notices.md)).
They hold the licence of every package and runtime pack of the target and the notices files these ship, so they follow the package versions.
For the Mac they also hold the workload packs (`Microsoft.MacCatalyst.*`), which the restore output does not name.
A package that only links to its licence has its text in [scripts/licences/packages/](../../../scripts/licences/packages/).

For the Mac the script signs its copy of the `.app` ad hoc and verifies the signature (`codesign --verify --strict`), so the zip never holds a bundle whose files changed after it was signed.
The new signature keeps the identifier, the entitlements, the flags and the runtime version that the .NET SDK gave its own.

Releases 0.1.0 and 0.1.1 are signed with no certificate on either platform, because a code-signing certificate and the Apple Developer account cost money every year, before anyone uses the app.
So the [README](../../../README.md#first-start-on-windows) walks players through the SmartScreen warning, and through [Open Anyway](../../../README.md#first-start-on-a-mac-experimental) on the Mac.

## Icons

App and tray icons are made from [assets/discord/cover.png](../../../assets/discord/cover.png).
The tray icon is a committed multi-size [tray.ico](../../../companion/Tf3Drpc.App/Resources/Tray/tray.ico) (16 to 64 px).
The menu bar icon on macOS is a committed [tray.png](../../../companion/Tf3Drpc.App/Resources/Tray/tray.png) (36 px for 18 points), bundled as `tray.png`.
On Windows the title bar of the settings window shows the tray icon, while macOS keeps its native title bar.

## Process owner check

[GameProcessService](../../../companion/Tf3Drpc.App/Services/Game/GameProcessService.cs) takes the first process called `TransportFever3` that belongs to the current user.
It asks `PlatformProcessOwnerUtils.IsOwnedByCurrentUser(Process)`, an alias in [GlobalUsings.cs](../../../companion/Tf3Drpc.App/GlobalUsings.cs).
A process of another account can have the name too.
Its start time would stay unreadable, and the start time is what keeps the lines of the previous session out ([reading it](../025-game-log.md#reading-it)).
A process of the user whose start time or path cannot be read is still accepted.
Any failure of the owner check counts as "not owned", so the game of a user whose process cannot be opened is not shown.

Three other rules would not do as well:

- Refusing a process without a start time would drop a real game whose start time is briefly unreadable.
- Checking that the folder of the process ends in `steamapps/common/Transport Fever 3` would not help, because a decoy can be put in a folder with that name.
- Comparing the session ID instead of the owner is weaker, because it tells which login session a process runs in and not which account owns it.

Each system asks for the owner in its own way:

- **Windows** ([ProcessOwnerUtils.cs](../../../companion/Tf3Drpc.App/Platforms/Windows/ProcessOwnerUtils.cs)): `OpenProcess` with `PROCESS_QUERY_LIMITED_INFORMATION` and `OpenProcessToken` with `TOKEN_QUERY` through CsWin32, then the token's user as `WindowsIdentity.User` against the user of `WindowsIdentity.GetCurrent()`.
  A process of another account normally fails at `OpenProcess` or `OpenProcessToken`.
- **macOS** ([ProcessOwnerUtils.cs](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/ProcessOwnerUtils.cs)): `proc_pidinfo` with `PROC_PIDTBSDINFO` from libSystem, whose `pbi_uid` (the effective user ID) is compared with `geteuid()`.
  The effective ID is the one the process acts with, so a process with the user's real ID but another effective ID does not count.

`AllowUnsafeBlocks` is on in both platform groups of the project file, because the code of CsWin32 and of `[LibraryImport]` needs it.

## Game folder

Each path service ([WindowsPathService](../../../companion/Tf3Drpc.App/Platforms/Windows/WindowsPathService.cs), [MacPathService](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacPathService.cs)) gives its base class [PathServiceBase](../../../companion/Tf3Drpc.App/Services/General/PathServiceBase.cs) what differs between the systems.
That is the [data folder](045-portable-operation.md#where-the-data-folder-is), the Steam folder and the rule for comparing paths.
Paths compare as `OrdinalIgnoreCase` on Windows and `Ordinal` on macOS.
The base class finds the game folder from Steam's library list ([the game log](../025-game-log.md#finding-the-game-and-its-log)).

## Tray icon (Windows)

[WindowsTrayService](../../../companion/Tf3Drpc.App/Platforms/Windows/WindowsTrayService.cs) uses the `TrayIcon` of WinUIEx rather than `H.NotifyIcon.WinUI`.
Both behave the same, and WinUIEx has no AOT warnings, is actively maintained and is used by Microsoft apps.

## Menu bar (macOS)

[MacTrayService](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacTrayService.cs) creates the `NSStatusItem`, its menu and a small Objective-C target object for the menu actions through [ObjCRuntimeUtils](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/ObjCRuntimeUtils.cs) (`objc_msgSend` through `[LibraryImport]`, one declaration per signature).
The menu matches the Windows tray and has one item more, "Open Data Folder", which opens the data folder in Finder through `NSWorkspace`, because Finder hides the Library.

## macOS project settings

- `LSUIElement=true` as an `AppManifestEntry` item in the project file, so the app starts without a Dock icon and has one only [while its window is open](065-settings-window.md#macos-window-behaviour).
- No App Sandbox: the MAUI template turns it on, so the entry is removed from [Entitlements.plist](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/Entitlements.plist) (see [the game log](../025-game-log.md#finding-the-game-and-its-log)).
- The app is never published through the Mac App Store, because the store requires the App Sandbox, which blocks the Steam folder and Discord's socket.
- The UIKit scene lifecycle, which the Xcode 27 SDKs require and the MAUI templates include.

## .NET 11 MAUI features we use

| Feature | Use |
|---|---|
| Native AOT as opt-in for publishing (CoreCLR otherwise) | `PublishAot` for releases |
| XAML source generation (`MauiXamlInflator=SourceGen`) | AOT-safe XAML with lazy resource dictionaries; every binding is compiled (`MAUIG2024`, `MAUIG2045` and `IL2026` are errors) |
| Implicit XAML namespaces | the root elements leave out the default `xmlns` and `xmlns:x` declarations |
| `OnAppInstanceActivated` / `AppInstance` | single instance on Windows |
| `AppManifestEntry` items | `LSUIElement` |
