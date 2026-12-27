---
title: Projects and build setup
type: reference
summary: The projects, their folders, the build settings and the size of the published app.
audience: [agent, human]
covers: [TF3-DRPC.slnx, global.json, .editorconfig, companion/.editorconfig, Analyzers.globalconfig, Directory.Build.props, Directory.Build.targets, Directory.Packages.props, NuGet.config, companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.Core/Tf3Drpc.Core.csproj, tests/Tf3Drpc.Core.Tests/Tf3Drpc.Core.Tests.csproj]
last_reviewed: 2026-12-27
status: current
---

# Projects and build setup

This page lists the projects, folders and build settings of the [companion app](005-overview.md), and what keeps the published app small.
The commands are in [build and publish](../../200-development/025-build-and-publish.md), the traps in [build pitfalls](../../600-knowledge/005-build-pitfalls.md).

## Projects

| Project | Content |
|---|---|
| [Tf3Drpc.Core](../../../companion/Tf3Drpc.Core/) (`net11.0`, `IsAotCompatible`) | log reader and parser, states, the monitor tick (`GameMonitor`), presence texts, `.mo` reader, settings file, Discord IPC client |
| [Tf3Drpc.App](../../../companion/Tf3Drpc.App/) (MAUI; Windows and Mac Catalyst) | settings window, tray / menu bar icon, platform code (paths, `DATA` location, single instance) |
| [Tf3Drpc.Core.Tests](../../../tests/Tf3Drpc.Core.Tests/) (`net11.0`) | every Core part: parser and follower on the [log samples](../log-samples/), state machine, the monitor tick (`GameMonitor`, with fakes for its services), presence texts, `.mo` reader, languages, settings, Discord frames and client (with an in-memory fake Discord) |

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
| `Messages/` | messenger records (app) |
| `Serialization/` | the one `JsonSourceGenContext` of the project, and the lenient converters that let a value of the wrong type cost only that value (`LenientInt64Converter` for the status, `LenientStringConverter`, `LenientBooleanConverter` and `LenientTemplatesConverter` for the settings) |
| `Models/` | records with many values or a list: the settings, the status line of the mod, the events of the game log, the messages to Discord and the languages (Core) |
| `Services/` | the work of the program, with each interface beside its implementation: in Core the reader of the log, the states, the monitor tick, the presence texts and the Discord client, in the app the services around them. `PathServiceBase` holds what the two path services share |
| `Structs/` | small results with several values (Core) |
| `Utilities/` | `…Utils` static helpers, such as `RegexUtils` (Core) |
| `Platforms/Windows/`, `Platforms/MacCatalyst/` | the platform implementations of the path, single instance, tray and window services, the picker and check box handlers, the process owner check, the Windows administrator check and `ObjCRuntimeUtils` for the Mac (app). `GlobalUsings.cs` names them for the code of both platforms |
| `Views/`, `ViewModels/` | the settings window and page in XAML, the settings view model and the picker items (`LanguageOption`, `ThemeOption`, `PresetOption`, `PlaceholderOption`, `IDescribedOption`) (app) |
| `Resources/` | the own texts as `.resx` (Core); the tray and menu bar icons (app) |

## Build setup

The rules are in [C# rules of this project](../../000-handbook/115-csharp.md) and [Native AOT in this project](../../000-handbook/135-native-aot.md).

- [global.json](../../../global.json): `sdk.version` `11.0.101` (`allowPrerelease: false`, `rollForward: latestPatch`), `sdk.workloadVersion` `11.0.101.1` (MAUI `11.0.0`, Mac Catalyst SDK `27.2.11078`), `test.runner` `Microsoft.Testing.Platform`.
- At the root of the repository, where the commands run:
  - [TF3-DRPC.slnx](../../../TF3-DRPC.slnx).
  - [Directory.Build.props](../../../Directory.Build.props): the build policy, Debug and Release settings, trim analysis, our 13 satellite languages, file properties, and `EnableWindowsTargeting` so the Windows projects restore on macOS.
  - [.editorconfig](../../../companion/.editorconfig): the local analyser entries on top of the [.editorconfig](../../../.editorconfig) at the repository root.
    They turn on again two rules of .NET that the root file turns off (CA1515, CS1591), because the .NET analysers ship with the framework and follow its guidance.
  - [Analyzers.globalconfig](../../../Analyzers.globalconfig): raises every analyser rule that is on by default and reports below a warning to a warning ([why](../../000-handbook/115-csharp.md#analysers)).
    After an analyser update, add the new rules that are on and report below a warning, except those the root `.editorconfig` configures.
  - [Directory.Build.targets](../../../Directory.Build.targets): switches on [runtime async](#runtime-async) and keeps the `.xml` doc files out of the output.
  - [Directory.Packages.props](../../../Directory.Packages.props): central package versions.
    The analysers Meziantou, Roslynator and Sonar and `ThisAssembly.AssemblyInfo` are `GlobalPackageReference`s.
  - [NuGet.config](../../../NuGet.config): nuget.org only.
    Feeds from a user- or machine-wide NuGet configuration would otherwise cause NU1507.
  - [The app project](../../../companion/Tf3Drpc.App/Tf3Drpc.App.csproj): MAUI, Windows, Native AOT, size and security settings, and the build targets listed under [publish size](#publish-size) and [extra app targets](#extra-app-targets).
- Every props and project file uses the same layout: topic groups with a comment header, alphabetical inside a group, a doc link after a non-obvious property.
- Build policy: `LangVersion` latest (C# 15), `Nullable` enable, `ImplicitUsings` disable, `Features` Strict and [runtime async](#runtime-async), `CheckForOverflowUnderflow`, `CheckSdkVulnerabilities` (NETSDK1238 and NETSDK1239 warn about a vulnerable or unsupported SDK).
  `AnalysisLevel` is latest-all, with `EnforceCodeStyleInBuild`, `GenerateDocumentationFile` and nullable warnings as errors.
- Configurations Debug and Release only, no `Testing`.
  The solution names the platforms `x64` and `ARM64` (`x64` is the default) so the configuration picker shows them.
  It maps every project to `AnyCPU` under both, and the CPU comes from the `RuntimeIdentifier` (`maccatalyst-arm64`, or `-r` at publish).
  Release has no symbols (`DebugType none`); Debug embeds them.
  `UseArtifactsOutput` puts all output in `artifacts/`.
- Tests: xunit v3 on Microsoft.Testing.Platform.
- `Tf3Drpc.Core` and the app set `ThisAssemblyNamespace`: `InternalsVisibleTo` makes the generated `ThisAssembly` class of Core visible to the app and the tests, and without a namespace the two global classes collide (CS0436).
  XAML refers to it as `{x:Static asm:ThisAssembly.Info.InformationalVersion}` with `xmlns:asm="clr-namespace:Tf3Drpc.App"`.

## Runtime async

[Directory.Build.targets](../../../Directory.Build.targets) adds `runtime-async=on` to `Features`, so the runtime runs our async methods itself in place of state machines from the compiler.
What that changes is in [Runtime Async](../../000-handbook/120-csharp-json-aot-and-analysers.md#runtime-async).

- The .NET 11 libraries are built this way, and it works with CoreCLR, which runs Debug builds on both platforms, and with Native AOT, which runs the releases.
- It is still a preview feature in .NET 11, although the compiler switch needs no `EnablePreviewFeatures`.
- Methods that return a `Task` or `ValueTask` have no state machine, so live stack traces and the debugger show the real call chain, and those calls cost less.
  Exception stack traces look the same as without it.
- `async void` event handlers and async iterators keep the state machine of the compiler.
- As a preview it may change in a .NET 11 servicing update or in .NET 12.
  A problem in it would show up first in the async code paths, the Discord connection and the monitor loop.
- A project opts out with `<UseRuntimeAsync>false</UseRuntimeAsync>` in its project file.
  The SDK does not know that property: `Directory.Build.targets` reads it, as the dotnet/runtime repository does.
  The switch is in the targets file and not in the props file, because the props file is imported before the project file sets anything.

## Publish size

The Windows publish is about 83 MB, and `TF3-DRPC.exe` about 25 MB; without the measures below it was 305 MB.

| Measure | Saving |
|---|---|
| No `.pdb` in Release | 158 MB |
| `ExcludeAssets="all"` for parts of the Windows App SDK that MAUI pulls in but the app doesn't use: `Microsoft.WindowsAppSDK.AI`, `.ML`, `.Search` (since MAUI 11.0.0, 3.5 MB), `.Widgets`, `Microsoft.Windows.AI.MachineLearning` (`onnxruntime.dll`, `DirectML.dll`) and `Microsoft.Web.WebView2` | ~43 MB |
| Target `RemoveUnusedMuiFromPublish`: WinUI `.mui` resources only for our 13 languages, not 119 | ~3.5 MB |
| Target `RemoveWindowsTileImages`: no MAUI tile and logo images; the unpackaged app uses the `.ico` | a few MB |
| AOT switches in the app project: `OptimizationPreference Size`, `TrimMode Full`, unused runtime features off, C#/WinRT size options | ~7 MB of the exe |

- The rest is mostly the self-contained Windows App SDK, which a portable app has to carry.
  Going much lower would mean pure WinUI 3 without MAUI.
- The six excluded packages are pinned to the versions MAUI resolves.
  Raise them only together with MAUI, because raising them alone would mix runtime versions.
- Leaving out `Microsoft.Web.WebView2` makes the publish print 20 ILC messages "will always throw because: Failed to load assembly 'Microsoft.Web.WebView2.Core.Projection'", for the web view code in MAUI and WinUI.
  The app has no web view, so that code never runs; the messages are expected (see [Native AOT](../../000-handbook/135-native-aot.md#warnings-of-the-publish)).
- The macOS `.app` is about 21 MB (10 MB zipped), nearly all of it the Native AOT executable: macOS brings AppKit and UIKit, so nothing like the Windows App SDK has to ship.
  The publish runs the full build first (`UseOptimizedPublish` is `false`, the .NET 11 default), and from clean output folders the `.app` holds only the executable and its resources ([build pitfalls](../../600-knowledge/005-build-pitfalls.md#the-macos-app-of-a-publish-is-about-100-mb)).
  `NoDSymUtil` keeps the 44 MB `.dSYM` that a Native AOT build writes by default since .NET 11 out of `artifacts/`, because Release has no symbols.

## Extra app targets

Two more app targets are needed for a working build:

- `AddReferenceSatellitesToIlc`: Native AOT can't load satellite assemblies at runtime, and ILC only compiles in those of NuGet packages.
  This target adds the Core's translations.
  Without it the app's own texts are English only, while the tests still pass.
- `MarkWindowsAppSdkSourcesAsGenerated`: marks the Windows App SDK's `UndockedRegFreeWinRT-AutoInitializer.cs` as generated code, so its CA5392 isn't ours.
