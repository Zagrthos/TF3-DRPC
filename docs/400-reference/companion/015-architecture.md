---
title: Companion app architecture
type: reference
summary: The builder, the services, the messages and the source generators of the companion app.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/MauiProgram.cs, companion/Tf3Drpc.App/Extensions/General/ServiceCollectionExtensions.cs, companion/Tf3Drpc.App/Services/**, companion/Tf3Drpc.Core/Services/General/**, companion/Tf3Drpc.Core/Services/Monitor/**, companion/Tf3Drpc.Core/Messages/**]
last_reviewed: 2026-12-28
status: current
---

# Companion app architecture

How the [companion app](005-overview.md) is built: services do the work, and the UI only presents.
The rules the parts follow are in [architecture patterns](../../000-handbook/105-architecture-patterns.md).

## Structure

- **Builder:** MAUI's `MauiAppBuilder` in [MauiProgram.cs](../../../companion/Tf3Drpc.App/MauiProgram.cs) provides DI and logging.
  No Generic Host and no hosted services: MAUI doesn't run them, and the background work is one loop.
- **Services:** one interface per service in [Services/](../../../companion/Tf3Drpc.App/Services/), beside its implementation, registered in [ServiceCollectionExtensions](../../../companion/Tf3Drpc.App/Extensions/General/ServiceCollectionExtensions.cs) in dependency tiers, injected through primary constructors.
  Platform-specific implementations (tray, single instance, paths) sit behind the same interfaces.
  The interfaces that the settings view model takes are in [Core](../../../companion/Tf3Drpc.Core/Services/), because the view model and its tests cannot reference the app.
- **Background loop:** `IMonitorService` runs one `PeriodicTimer` (1 s) from app start until exit (`CancellationToken`) and sends an `AppStatusChangedMessage` when a tick changed the status.
  The tick itself is Core's [GameMonitor](../../../companion/Tf3Drpc.Core/Services/Monitor/GameMonitor.cs) (tested in [Tf3Drpc.Core.Tests](../../../tests/Tf3Drpc.Core.Tests/)): it checks the game process, reads new log lines and lets the Discord service send or reconnect.
  It reaches the services through narrow Core interfaces (`IGameProcessSource`, `IGamePathResolver`, `ISettingsSource`, `ILanguageResolver`, `IPresenceBuilder`, `IPresenceSink`) that the app's service interfaces inherit, and owns the log reader and the state machine.
  It asks for the paths again every 15 s (`MonitorConstants.PathRetryInterval`) while the log, the profile or the game folder is missing, or while the log it found is older than the running game.
  The warning "The game's files were not found yet" comes once per lost log path, not on every retry, and a found log path re-arms it.
  "Game paths: …" is logged only when the paths change.
- **Messages:** `IMessenger` (`WeakReferenceMessenger`) with immutable records in [Messages/](../../../companion/Tf3Drpc.Core/Messages/).
  `AppStatusChangedMessage` carries the game state, the Discord connection, the language and the presence texts; `SettingsChangedMessage` carries the settings after a change; `LogFileUnavailableMessage` tells the settings window that the daily log file can't be written.
  Receivers use the status of the message, because the loop updates the shared one.
  The settings view model derives from `ObservableRecipient` and registers each message by its type in `OnActivated`, because only the base method needs the reflection that Native AOT does not have (IL2026, IL3050).
  [RecipientUtils](../../../companion/Tf3Drpc.Core/Utilities/General/RecipientUtils.cs) activates it and is the only place that suppresses the two warnings.
  The services that receive a message register it directly, and all receivers live as long as the app.
- **View model:** [SettingsViewModel](../../../companion/Tf3Drpc.Core/ViewModels/Settings/SettingsViewModel.cs) in Core, with CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`) and without a type of MAUI, so the [tests](../../../tests/Tf3Drpc.Core.Tests/ViewModels/Settings/SettingsViewModelTests.cs) cover it.
- **Exceptions that nobody caught:** [ExceptionReporter](../../../companion/Tf3Drpc.App/Services/General/ExceptionReporter.cs) writes them to the log.
  On both systems the app goes on after one of a task that nobody awaited.
  The rest depends on who called the code, tried on Windows with a deliberate exception in each place:

  | Place on Windows | What happens |
  |---|---|
  | The start before the services exist, which is `MauiProgram.CreateMauiApp`, only read in the code | The app ends without a line in the log, because nothing can write one yet |
  | The rest of the start, until `OnLaunched` returns | Logged, and the app ends, because it would otherwise run without its window, and every later start would hand over to it and exit |
  | A click on an entry of the tray menu | Logged, and the app goes on |
  | The setter of a binding, such as that of the store button | MAUI catches it, so the app goes on without a line in the log |
  | Work that was posted to the main thread, such as new texts of the tray menu or the window that a second start asks for | Logged by [MainThreadServiceBase](../../../companion/Tf3Drpc.Core/Services/General/MainThreadServiceBase.cs), and the app goes on, because WinUI would tell nobody about it. A test covers it, and it was not tried in the app |
  | A click on the tray icon itself | Logged, and the app ends, because the call comes from a window message and not from WinUI |
  | The closing of the window | The app ends without a line in the log, because WinUI tells nobody about it |

## Services

| Service | Does |
|---|---|
| `IMonitorService` | the background loop: the timer and the messenger around Core's `GameMonitor` |
| `IPathService` | [data folder](045-portable-operation.md#where-the-data-folder-is) (probed again on a save when it wasn't writable), the take-over of an old one on the Mac, Steam folder, user data (the account whose log isn't dated in the future), game log, game folder (from Steam's library list); whether the daily log file is written |
| `ISettingsService` | `settings.json` in the data folder: language, theme, preset, templates, store button |
| `IThemeService` | the theme of the settings window, at the start and after each change |
| `IContrastService` | whether the system asks for more contrast, and on Windows the colours that the user chose for it |
| `IColourService` | the program's own colours in the resources, for the theme and the contrast of the moment |
| `IGameProcessService` | whether the game runs (the first process of that name that belongs to the current user), its executable path |
| `ITranslationService` | game texts from the `.mo` files in the chosen language and in the game's language (for "New Game"), own texts, the chosen language |
| `IPresenceService` | builds the presence from state, status, settings and texts, and the preview from the last status (also for the preset tooltips) |
| `IDiscordService` | Discord connection, reconnect, rate limit; closes the connection when there is nothing to show |
| `ITrayService` | tray icon (Windows) / menu bar icon (macOS) |
| `ISingleInstanceService` | one running instance |
| `IWindowService` | the settings window: starts hidden, closing hides it, shown centred on the primary display; tells when it has come on the screen |
| `IScreenReaderService` | gives a message to the screen reader, and tells whether the window is there |
| `IMainThreadService` | runs work on the thread of the window, and writes its failure to the log |
| `ILinkService` | opens a link in the browser of the system |
| `IAppLifecycleService` | exit: stops the loop, clears the presence, raises `Exiting` (the tray icon goes, a pending template edit is saved), quits |

## Source generators

Used wherever they exist:

| Generator | For |
|---|---|
| `System.Text.Json` source generation (`JsonSerializerContext`) | settings, the status line, Discord frames; reflection is off (`JsonSerializerIsReflectionEnabledByDefault=false`) |
| `[LoggerMessage]` | all logging, in the class `LogMessages` of each project ([App](../../../companion/Tf3Drpc.App/Logging/General/LogMessages.cs), [Core](../../../companion/Tf3Drpc.Core/Logging/General/LogMessages.cs)) |
| `[GeneratedRegex]` (with a timeout, in [RegexUtils.cs](../../../companion/Tf3Drpc.Core/Utilities/General/RegexUtils.cs)) | log line header, the mission number of the `Campaign/mission:` line, the game build line, the language code in `profile.lua` (after `LuaUtils.StripComments` removed its Lua comments) |
| CsWin32 | native calls on Windows: the process owner check and the administrator check with its message box. [NativeMethods.txt](../../../companion/Tf3Drpc.App/NativeMethods.txt) names the functions, and the package writes the declarations |
| `[LibraryImport]` | native calls on macOS, for which no package writes them: the process owner check and the Objective-C runtime |
| CommunityToolkit.Mvvm | properties and commands of the view model |
| MAUI XAML source generation | the settings window |
| `ThisAssembly.AssemblyInfo` | app name and version without reflection |
| `.resx` strongly typed resources | own texts in 13 languages |
