---
title: Projects and build setup
type: reference
summary: The projects, their folders, the build settings and the size of the published app.
audience: [agent, human]
covers: [TF3-DRPC.slnx, global.json, .editorconfig, Directory.Build.props, Directory.Build.targets, Directory.Packages.props, Shared.Packages.props, NuGet.config, companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.Core/Tf3Drpc.Core.csproj, tests/Tf3Drpc.Core.Tests/Tf3Drpc.Core.Tests.csproj]
last_reviewed: 2026-12-27
status: current
---

# Projects and build setup

This page lists the projects, folders and build settings of the [companion app](005-overview.md), and what keeps the published app small.
The commands are in [build and publish](../../200-development/025-build-and-publish.md), the traps in [build pitfalls](../../600-knowledge/005-build-pitfalls.md).

## Projects

| Project | Content |
|---|---|
| [Tf3Drpc.Core](../../../companion/Tf3Drpc.Core/) (`net11.0`, `IsAotCompatible`) | log reader and parser, states, the monitor tick (`GameMonitor`), presence texts, `.mo` reader, settings file, the take-over of an old data folder, Discord IPC client, the view model of the settings window |
| [Tf3Drpc.App](../../../companion/Tf3Drpc.App/) (MAUI; Windows and Mac Catalyst) | settings window, tray / menu bar icon, platform code (paths, data folder, single instance) |
| [Tf3Drpc.Core.Tests](../../../tests/Tf3Drpc.Core.Tests/) (`net11.0`) | every Core part: the parser of the game log on the [log samples](../log-samples/), its follower, state machine, the monitor tick (`GameMonitor`, with fakes for its services), presence texts, `.mo` reader, languages, settings, Discord frames and client (with an in-memory fake Discord), the view model of the settings window |

`Tf3Drpc.Core` needs no UI, so it builds and tests anywhere without the MAUI workload.

## Folders

A folder says what kind of type it holds, and the folders in it are the areas: `Discord/`, `Game/`, `GameLog/`, `Monitor/`, `Presence/`, `Settings/`, `Translation/`, and `General/` for what several areas use.
In both projects, as far as they apply:

| Folder | Content |
|---|---|
| `Constants/` | `<Area>Constants` classes with shared limits and tuning values, without folders for the areas |
| `Enums/` | enums; their texts and keys come from `EnumExtensions` |
| `Extensions/` | `ServiceCollectionExtensions` (app), `EnumExtensions`, as C# 14 `extension` blocks |
| `Logging/` | `LogMessages` with all `[LoggerMessage]` methods of the project |
| `Messages/` | messenger records (Core) |
| `Serialization/` | the one `JsonSourceGenContext` of the project, and the lenient converters that let a value of the wrong type cost only that value (`LenientInt64Converter` for the status, `LenientStringConverter`, `LenientBooleanConverter` and `LenientTemplatesConverter` for the settings) |
| `Models/` | records with many values or a list: the settings, the status line of the mod, the events of the game log, the messages to Discord and the languages (Core) |
| `Services/` | the work of the program, with each interface beside its implementation: in Core the reader of the log, the states, the monitor tick, the presence texts and the Discord client, in the app the services around them. The interfaces of the app services that the view model takes are in Core. `PathServiceBase` holds what the two path services share |
| `Structs/` | small results with several values (Core) |
| `Utilities/` | `…Utils` static helpers, such as `RegexUtils` (Core) |
| `Platforms/Windows/`, `Platforms/MacCatalyst/` | the platform implementations of the path, single instance, tray, window and contrast services, the picker handlers, the switch handler of the Mac, the process owner check, the Windows administrator check and `ObjCRuntimeUtils` for the Mac (app). `GlobalUsings.cs` names them for the code of both platforms |
| `Views/` | the settings window and page in XAML (app) |
| `ViewModels/` | the settings view model and the picker items (`LanguageOption`, `ThemeOption`, `PresetOption`, `PlaceholderOption`, `IDescribedOption`) (Core) |
| `Resources/` | the own texts as `.resx` (Core); the tray and menu bar icons (app) |

## Build setup

The rules are in [C# rules of this project](../../000-handbook/115-csharp.md) and [Native AOT in this project](../../000-handbook/135-native-aot.md).

- [global.json](../../../global.json): `sdk.version` `11.0.101` (`allowPrerelease: false`, `rollForward: latestPatch`), `sdk.workloadVersion` `11.0.101.1` (MAUI `11.0.0`, Mac Catalyst SDK `27.2.11078`), `test.runner` `Microsoft.Testing.Platform`.
- At the root of the repository, where the commands run:
  - [TF3-DRPC.slnx](../../../TF3-DRPC.slnx).
  - [Shared.Build.props](../../../Shared.Build.props) and [Shared.Build.targets](../../../Shared.Build.targets): the general build policy, the severity of the trim and Native AOT warnings, reproducible builds, the banned symbols and [runtime async](#runtime-async).
    Each setting has its reason beside it.
  - [Directory.Build.props](../../../Directory.Build.props): imports the first of the two and adds what only this project has, such as our 13 satellite languages, the file properties, the version, and `EnableWindowsTargeting` so the Windows projects restore on macOS.
  - [Directory.Build.targets](../../../Directory.Build.targets): imports the second one.
  - [.editorconfig](../../../.editorconfig): the severity of every analyser rule, with [our own entries](../../000-handbook/115-csharp.md#analysers) at the end.
  - [src/CodeRules.Analyzers](../../../src/CodeRules.Analyzers/): the analysers of the rules `RUL0001` and up, which run in every other project ([what they check](../../000-handbook/240-rul-analysers.md)).
  - [src/SharedCode](../../../src/SharedCode/): [ready-made classes](../../000-handbook/540-ready-made-sources.md), which `Tf3Drpc.Core` and its tests compile in file by file, as their project files name them.
  - [BannedSymbols.txt](../../../BannedSymbols.txt) and [BannedSymbols.Aot.txt](../../../BannedSymbols.Aot.txt): what our code must not call, with the reason.
  - [Directory.Packages.props](../../../Directory.Packages.props): central package versions, with `ThisAssembly.AssemblyInfo` as a `GlobalPackageReference`.
  - [Shared.Packages.props](../../../Shared.Packages.props): the versions of the analysers, which are `GlobalPackageReference`s, and of most test packages.
    The file above imports it.
  - [NuGet.config](../../../NuGet.config): nuget.org only.
    Feeds from a user- or machine-wide NuGet configuration would otherwise cause NU1507.
  - [The app project](../../../companion/Tf3Drpc.App/Tf3Drpc.App.csproj): MAUI, Windows, Native AOT, size and security settings, and the build targets listed under [publish size](#publish-size) and [extra app targets](#extra-app-targets).
- Every props and project file uses the same layout: topic groups with a comment header, alphabetical inside a group, a doc link after a non-obvious property.
- Configurations Debug and Release only, no `Testing`.
  The solution names the platforms `x64` and `ARM64` (`x64` is the default) so the configuration picker shows them.
  It maps every project to `AnyCPU` under both, and the CPU comes from the `RuntimeIdentifier` (`maccatalyst-arm64`, or `-r` at publish).
  Both embed the symbols in the assemblies.
  The publish reads them there and writes the names of the files and the lines of the code into the program (`StackTraceLineNumberSupport`), so an exception in the log of a player names its line.
  No symbol file ships or is kept anywhere.
  `UseArtifactsOutput` puts all output in `artifacts/`.
- Tests: xunit v3 on Microsoft.Testing.Platform.
- `Tf3Drpc.Core` and the app set `ThisAssemblyNamespace`: `InternalsVisibleTo` makes the generated `ThisAssembly` class of Core visible to the app and the tests, and without a namespace the two global classes collide (CS0436).
  XAML refers to it as `{x:Static asm:ThisAssembly.Info.InformationalVersion}` with `xmlns:asm="clr-namespace:Tf3Drpc.App"`.

## Runtime async

[Shared.Build.targets](../../../Shared.Build.targets) adds `runtime-async=on` to `Features`, so the runtime runs our async methods itself in place of state machines from the compiler.
What that changes is in [Runtime Async](../../000-handbook/120-csharp-json-aot-and-analysers.md#runtime-async).

- The .NET 11 libraries are built this way, and it works with CoreCLR, which runs Debug builds on both platforms, and with Native AOT, which runs the releases.
- It is still a preview feature in .NET 11, although the compiler switch needs no `EnablePreviewFeatures`.
- Methods that return a `Task` or `ValueTask` have no state machine, so live stack traces and the debugger show the real call chain, and those calls cost less.
  Exception stack traces look the same as without it.
- `async void` event handlers and async iterators keep the state machine of the compiler.
- As a preview it may change in a .NET 11 servicing update or in .NET 12.
  A problem in it would show up first in the async code paths, the Discord connection and the monitor loop.
- The switch is in the targets file and not in the props file, because the props file is imported before the project file sets its framework.

## Publish size

The Windows publish is about 84 MB, and `TF3-DRPC.exe` about 26 MB.
Without the measures in this table it was 305 MB.

| Measure | Saving |
|---|---|
| No symbol file in the publish (`CopyOutputSymbolsToPublishDirectory` is `false`) | 158 MB |
| `ExcludeAssets="all"` for parts of the Windows App SDK that MAUI pulls in but the app doesn't use: `Microsoft.WindowsAppSDK.AI`, `.ML`, `.Search` (since MAUI 11.0.0, 3.5 MB), `.Widgets`, `Microsoft.Windows.AI.MachineLearning` (`onnxruntime.dll`, `DirectML.dll`) and `Microsoft.Web.WebView2` | ~43 MB |
| Target `RemoveUnusedMuiFromPublish`: WinUI `.mui` resources only for our 13 languages, not 119 | ~3.5 MB |
| Target `RemoveWindowsTileImages`: no MAUI tile and logo images; the unpackaged app uses the `.ico` | a few MB |
| AOT switches in the app project: `OptimizationPreference Size`, unused runtime features off, C#/WinRT size options | ~7 MB of the exe |

- The rest is mostly the self-contained Windows App SDK, which a portable app has to carry.
  Going much lower would mean pure WinUI 3 without MAUI.
- The six excluded packages are pinned to the versions MAUI resolves.
  Raise them only together with MAUI, because raising them alone would mix runtime versions.
- Leaving out `Microsoft.Web.WebView2` makes the publish print 20 ILC messages "will always throw because: Failed to load assembly 'Microsoft.Web.WebView2.Core.Projection'", for the web view code in MAUI and WinUI.
  The app has no web view, so that code never runs; the messages are expected (see [Native AOT](../../000-handbook/135-native-aot.md#warnings-of-the-publish)).
- The macOS `.app` is about 21 MB (10 MB zipped), nearly all of it the Native AOT executable: macOS brings AppKit and UIKit, so nothing like the Windows App SDK has to ship.
  The publish runs the full build first (`UseOptimizedPublish` is `false`, the .NET 11 default), and from clean output folders the `.app` holds only the executable and its resources ([build pitfalls](../../600-knowledge/005-build-pitfalls.md#the-macos-app-of-a-publish-is-about-100-mb)).
  `NoDSymUtil` keeps the 44 MB `.dSYM` that a Native AOT build writes by default since .NET 11 out of `artifacts/`, because no symbol file is kept.

## Extra app targets

Three more app targets are needed for a working build:

- `AddReferenceSatellitesToIlc`: Native AOT can't load satellite assemblies at runtime, and ILC only compiles in those of NuGet packages.
  This target adds the Core's translations.
  Without it the app's own texts are English only, while the tests still pass.
- `KeepMauiTrimWarning`: keeps the known trim warning of MAUI from stopping the publish for Windows ([warnings of the publish](../../000-handbook/135-native-aot.md#warnings-of-the-publish)).
- `MarkWindowsAppSdkSourcesAsGenerated`: marks the Windows App SDK's `UndockedRegFreeWinRT-AutoInitializer.cs` as generated code, so its CA5392 isn't ours.
