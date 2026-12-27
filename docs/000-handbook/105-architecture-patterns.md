---
title: Architecture patterns
type: rules
summary: The patterns of the companion app, from the builder, the services and the messages to the look and the code of one system.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Extensions/General/ServiceCollectionExtensions.cs, companion/Tf3Drpc.App/GlobalUsings.cs, companion/Tf3Drpc.App/CompanionApplication.xaml]
last_reviewed: 2026-12-28
status: current
---

# Architecture patterns

These rules hold for every part of the companion app, on top of the [C# rules for apps](140-csharp-apps.md).
How the app is built from them is in the [architecture of the app](../400-reference/companion/015-architecture.md).

## Services

1. **Dependency injection and logging come from the `MauiAppBuilder`,** without a Generic Host and without a hosted service, because MAUI starts neither and the app would carry a second life cycle.
2. **Work in the background runs in the one loop of `IMonitorService`,** because several loops would read the log and talk to Discord at the same time.
3. **Each service has an interface and gets what it needs through its primary constructor,** because the two systems have different implementations and the tests use their own.
4. **A service copies its constructor parameters into `private readonly` fields and uses those,** because a captured parameter can be assigned by mistake.
5. **A service does the work and returns identifiers and values, and the presentation turns them into text,** because only the presentation knows the language.
6. **The registration stands in `ServiceCollectionExtensions`,** with `AddAppServices` and `AddAppViewModels`, and its comments name the level of the dependencies and not the service, because the order shows what may depend on what.
7. **Logic that can be tested stands in `Tf3Drpc.Core`,** because the tests cannot reference the MAUI app.
8. **The settings view model gives a new warning to `IScreenReaderService`, and the view announces nothing,** because only the view model knows when a warning is new, and a test can then check it.
   This is an exception to the rule of *MAUI rules* that the view announces a message.

## Messages and results

1. **Parts that do not know each other talk through `IMessenger`,** with a message type for each subject, because a direct reference would tie the window to the loop.
2. **A value that is exactly one of several shapes, such as an event of the game log, is a `closed` record with a `sealed` record for each case,** and is matched with type patterns, because the compiler then reports a case that nobody handles.

## Screen readers

1. **A button with a text has a `SemanticProperties.Description` with the same text,** because MAUI finds the text of a button on Windows through a type that Native AOT drops, and the published app would then give the button no name.
   This is an exception to the rule of *MAUI rules* that a button with a text has none.

## The look of each system

1. **What looks different on the Mac comes from a handler, from a style whose name starts with `Mac`, or from a typed `OnPlatform<T>` value in a style that both systems take,** because the view itself then stays the same for both systems.
2. **A service of one system is named once, in the global aliases of the app,** and the other code uses those names, because a condition of the compiler in every file would be missed in one of them.
3. **A part of the project file for Windows only has the condition `'$([MSBuild]::GetTargetPlatformIdentifier($(TargetFramework)))' == 'windows'`,** because a comparison with the whole framework name breaks with the next version.
