---
title: Native AOT in this project
type: rules
summary: Where the generated code of the companion app lives, what the publish prints without a fault, and how the translations get into the program.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Tf3Drpc.App.csproj, companion/Tf3Drpc.Core/Tf3Drpc.Core.csproj, Directory.Build.props]
last_reviewed: 2026-12-27
status: current
---

# Native AOT in this project

The app and `Tf3Drpc.Core` are published with Native AOT, because the app then starts faster and is smaller.
These rules complete the general ones on [Native AOT and trimming](120-csharp-json-aot-and-analysers.md#native-aot-and-trimming).
`Tf3Drpc.Core.Tests` is not published, so they do not hold there.

## Generated code

1. **Each project has one `JsonSourceGenContext`,** and other options, such as indented output, come from a second instance with its own `JsonSerializerOptions`, because two contexts would generate the same code twice.
2. **Every log message is a method in `LogMessages`,** in a region for its level and there by class, so that all texts of the log can be read in one place.
3. **Every regular expression is a property in `RegexUtils`, and other code calls its helper methods,** because its time limit is then set in one place.
4. **The name and the version of the app come from `ThisAssembly.Info`, and the text of an enum value from a `switch` in `EnumExtensions`,** because both would otherwise need reflection.

## Warnings of the publish

1. **`TrimmerSingleWarn` is `false`,** because the publish otherwise prints one warning for a whole assembly and hides the others.
2. **A warning of the trimmer or of Native AOT is corrected and not suppressed,** because the published app can fail at the place that it names.
   The one exception is `RecipientUtils`, whose suppressions say why the code behind the warning never runs.
3. **One warning is known and not ours:** IL2070 in `Microsoft.Maui.Controls`, in the drag and drop of the `CollectionView` on Windows (`MauiItemsView.DragDrop.cs`), which the app does not use.
   It is not suppressed, because a suppression would also hide a new one of the same code.
   The target `KeepMauiTrimWarning` of the app project keeps it from stopping the publish, and one in our own code still stops every build.
   Look at it again after each update of MAUI (seen with 11.0.0).
4. **The messages "Method '...' will always throw because: Failed to load ..." are information and need no change,** because the code that they name never runs.
   - On Windows there are 20, about the web views of MAUI and WinUI, because the package `Microsoft.Web.WebView2` is left out ([size of the publish](../400-reference/companion/035-projects-and-build.md#publish-size)).
     The app has no web view and opens links in the browser of the system, so the package stays out.
   - On the Mac there is one, about ``UIKit.NSLayoutAnchor`1`` in the type map of the SDK.

## Translations

**A new translation is checked in the published program and not only in the tests,** because Native AOT compiles only the translations of packages into the program.
The target `AddReferenceSatellitesToIlc` in [Tf3Drpc.App.csproj](../../companion/Tf3Drpc.App/Tf3Drpc.App.csproj) adds those of our own projects.
