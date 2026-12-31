---
title: MAUI rules
type: rules
summary: How a MAUI application for Windows and the Mac is built, binds and starts, and how it handles themes, emphasis, screen readers, dialogues, controls and the form of a Mac application.
audience: [agent, human]
last_reviewed: 2026-12-26
status: current
---

# MAUI rules

These rules apply to an application with .NET MAUI 11 or later for Windows and the Mac, on top of the [interface rules](490-interface-rules.md), which hold for every toolkit, and the [C# rules for apps](140-csharp-apps.md).

## Building

<!-- conventions-check: allow link-first-mention - The file can be missing -->
1. **`global.json` holds `workloadVersion` beside the version of the SDK, and the packages of MAUI have the version `$(MauiVersion)`,** because two computers otherwise build the same commit with different versions of MAUI.
   Both then move in one change.
2. **`PublishAot` is `true` without a condition, and nothing sets `TrimMode`,** because the switches of MAUI [follow `PublishAot`](https://learn.microsoft.com/en-us/dotnet/maui/deployment/nativeaot), and the program should behave alike in each configuration.
   Native AOT trims everything by itself.
3. **The program is published with `dotnet publish` and never with `dotnet build -t:Publish`,** because the two [do not give the same result](https://learn.microsoft.com/en-us/dotnet/maui/deployment/nativeaot).
4. **Before each release the published program is started and used on Windows and on the Mac,** because Microsoft promises Native AOT for MAUI only on the systems of Apple, and some faults show only in the published program.
5. **A view uses nothing that needs reflection,** because it fails only in the published program:

   | Not | But |
   |---|---|
   | `{OnPlatform}` and `{OnIdiom}` | The classes `OnPlatform<T>` and `OnIdiom<T>` |
   | `[QueryProperty]` | The interface `IQueryAttributable` |
   | `LoadFromXaml` | A view that is compiled |
   | An implicit conversion operator of a type in XAML | A `TypeConverter` |
   | `SearchHandler.DisplayMemberName` | An `ItemTemplate` |

6. **The view models stand in a library without MAUI, and the tests cover them there,** because [the rule for desktop applications](490-interface-rules.md#desktop-applications) holds here too.
   A small interface of the project stands in front of `Dispatcher` and `MainThread`.
   No project uses Appium, because it needs Node.js, a server and one old version of a driver.

## Bindings

1. **Every view and every `DataTemplate` names its `x:DataType`, never `x:Object` or `x:Null`,** because [the build then checks the path](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/data-binding/compiled-bindings).
   A binding in C# has the form with a lambda and never a path in a string.
2. **The project keeps the default generator of XAML and lists `MAUIG2024`, `MAUIG2045` and `IL2026` in `WarningsAsErrors`,** because a wrong path otherwise fails only in the checks and not in a build of your own.
   The codes XC0022 to XC0025 of the documentation belong to the old generator and do nothing.

   | Mistake | Code |
   |---|---|
   | A path that does not exist, or `x:DataType="x:Object"` | MAUIG2045 |
   | A template without its own `x:DataType` | MAUIG2024 and MAUIG2045 |
   | No `x:DataType` at all | IL2026, and only with `PublishAot` |

3. **A C# expression in a view only compares or negates properties of the view model,** and everything longer is a property of the view model, because the view then stays easy to read and the logic can be tested.
   [C# expressions](https://learn.microsoft.com/en-us/dotnet/maui/xaml/csharp-expressions) are a preview, and this is the one exception to [the rule against previews](100-csharp-language.md).
   Open every view that has one after each update of MAUI, because the form can change with any version.
   `EnablePreviewFeatures` stays off, because it sets `LangVersion` to `preview`, and these expressions work without it.

   ```xml
   <!-- Wrong: a calculation in the view -->
   <Label Text="{Price * Count}" />

   <!-- Right -->
   <Label IsVisible="{GameBuild != null}" />
   <Button IsVisible="{!IsBusy}" />
   ```

4. **A nested path has a `FallbackValue` where the default of the property would be wrong,** such as `IsVisible`, which is `true` by default, because MAUI sets [the default of the property](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/data-binding/binding-fallbacks) when a part of the path is `null`.

## Start, services and threads

1. **Nothing is registered with `AddScoped`,** because [no scope ever ends](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/dependency-injection) in a MAUI application, so the service lives as long as the application.
   A view is transient, and what is shared is a singleton.
2. **A change of the interface or of a bound collection from another thread or from a message goes through `MainThread.BeginInvokeOnMainThread`,** or through `InvokeOnMainThreadAsync` where the caller waits for it, because MAUI brings [only the change of a property](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/data-binding/) to the right thread by itself.
3. **The [handler of the application](490-interface-rules.md#desktop-applications) is on `UnhandledException` of the WinUI application in `Platforms/Windows`, and on `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` on both systems,** because MAUI has no event of its own for it.
   Only the first one lets the application go on.
4. **A change in a handler of a control is made once at the start, in `ConfigureMauiHandlers`,** because it [reaches every control of this kind](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/handlers/customize), and beside one page it would do so only after that page was open.
   - Where only some controls are meant, they are a class of their own.
   - What a handler adds to the control of the system, it takes away in `DisconnectHandler`.
5. **The application uses neither `Preferences` nor `SecureStorage` nor `FileSystem.AppDataDirectory`,** because all three write to a place that the system chooses.
   Its settings are a file in the folder that the rules name for [Windows](490-interface-rules.md#desktop-applications) and for [the Mac](490-interface-rules.md#on-the-mac).

## Colours and text

1. **A colour has a value for light and one for dark, and stands once in the resources and never in a view,** because the view otherwise stays as it is when the theme changes.
   Each pair keeps [the contrast of the interface rules](490-interface-rules.md#user-interface).
2. **A view uses a colour of the program as a `DynamicResource`, and code of the platform replaces the colours while a contrast theme is on,** because `AppThemeBinding` knows only light and dark.
   - On Windows they become the colours that the user chose, and the controls themselves follow the contrast theme without help.
   - On the Mac they become [a set of the program](490-interface-rules.md#on-the-mac).
3. **One style in the resources is for emphasis, and no view sets `FontAttributes`,** because a view of MAUI can only ask for bold or italic.
   The style is semibold on Windows, as in every other program there, and bold on the Mac, where semibold needs the name of a font of the system.

   ```xml
   <Style x:Key="Emphasis" TargetType="Label">
     <Setter Property="FontFamily">
       <OnPlatform x:TypeArguments="x:String"><On Platform="WinUI" Value="Segoe UI Semibold" /></OnPlatform>
     </Setter>
     <Setter Property="FontAttributes">
       <OnPlatform x:TypeArguments="FontAttributes"><On Platform="MacCatalyst" Value="Bold" /></OnPlatform>
     </Setter>
   </Style>
   ```

4. **A window has the `TitleBar` of MAUI on Windows, 32 pixels high, and the bar of the system on the Mac,** because the user sees a program of the system and not the toolkit.
   It is 48 pixels high only with a search box or the picture of a person.

## Screen readers

1. **A control without a text of its own has `SemanticProperties.Description`, bound to the text of its label,** and a `Label` or a button with a text has none, because the description [replaces the text](https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/accessibility) that is spoken.
   With Native AOT on Windows a button with a text still has an empty name for a screen reader (2026-12-28), because [MAUI reads the text](https://github.com/dotnet/maui/blob/main/src/Core/src/Platform/Windows/MauiButtonAutomationPeer.cs) through a cast to `TextBlockAutomationPeer`, which the trimmer drops.
   A method that the program runs names this cast with [`[DynamicWindowsRuntimeCast(typeof(TextBlockAutomationPeer))]`](https://github.com/microsoft/CsWinRT/blob/master/src/WinRT.Runtime/Attributes.cs), and a comment says that MAUI makes it.
   The same holds for every cast of a library to a class of the Windows Runtime.
2. **The title of a section has `SemanticProperties.HeadingLevel`,** because a person with a screen reader jumps from heading to heading.
3. **Every interactive control has an `AutomationId`,** because a script finds it by that and not by its text.
4. **A message that appears without a move of the focus is also given to `SemanticScreenReader.Default.Announce`,** because MAUI has no `LiveSetting`.
   The view does it and not the view model, which knows no toolkit.

## Dialogues

**`DisplayAlertAsync` is for a message, and for a question whose answers both do no harm,** because it sets no default button and no safe one.
A dialogue that deletes or overwrites is the one of the system, behind a service: `ContentDialog` on Windows, and `UIAlertController` with a `PreferredAction` on the Mac.
So [Enter destroys nothing](490-interface-rules.md#dialogues).

## Controls

1. **The control fits what it does:**

   | Control | For |
   |---|---|
   | `Switch` with a label beside it | A state that changes at once, because it has no text for on and off |
   | `CheckBox` | A choice that takes effect later, or several choices of one group |
   | `RadioButton`s with one `GroupName` | One choice out of up to four, all of them visible |
   | `Picker` | One choice out of more |
   | `Border` with an icon and a text | A changed state of the application that stays for a while, because MAUI has no `InfoBar` |
   | `CollectionView` | A list that can grow, and never `BindableLayout`, which creates every item at once |

2. **A `CollectionView` stands in a `Grid`, in no `ScrollView` and in no stack,** because it otherwise [shows only some of its items](https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/collectionview/) or creates all of them.
3. **A picture of the program is a `MauiImage` with the `BaseSize` in which it is shown,** because MAUI has no way to [decode a large one in a smaller size](https://learn.microsoft.com/en-us/dotnet/maui/deployment/performance).
4. **An animation that our code starts is skipped when `UISettings.AnimationsEnabled` is `false` on Windows or `UIAccessibility.IsReduceMotionEnabled` is `true` on the Mac,** because MAUI reads neither.

## The form of a Mac application

**`UIDeviceFamily` has the value 6 in the `Info.plist` of the Mac,** because the program is otherwise [a scaled tablet application](https://learn.microsoft.com/en-us/dotnet/maui/mac-catalyst/user-interface-idiom).
In this form `Stepper` and `RefreshView` end the program with an exception, so no view has them, and `Picker` needs a handler of the project that shows a button with a menu.
A `Switch` has a grey box behind it while it is off, until a release holds [the correction of MAUI](https://github.com/dotnet/maui/pull/40936) (merged, but in no release on 2026-12-31).

## Validating a change of the interface

**Look at the view on Windows and on the Mac,** after the [general steps](490-interface-rules.md#validating-a-change-of-the-interface), because each system draws its own controls.
