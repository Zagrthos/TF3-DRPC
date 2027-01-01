---
title: Settings window
type: reference
summary: The settings window, namely its placement, layout, theme, colours, pickers, accessibility and its look on the Mac.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Views/**, companion/Tf3Drpc.App/CompanionApplication.xaml, companion/Tf3Drpc.App/Constants/AppConstants.cs, companion/Tf3Drpc.App/Services/Settings/ThemeService.cs, companion/Tf3Drpc.App/Services/General/ColourService.cs, companion/Tf3Drpc.App/Services/General/ScreenReaderService.cs, companion/Tf3Drpc.App/Constants/ColourConstants.cs, companion/Tf3Drpc.Core/ViewModels/**, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacWindowService.cs, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacPickerHandler.cs, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacSwitchHandler.cs, companion/Tf3Drpc.App/Platforms/MacCatalyst/MacContrastService.cs, companion/Tf3Drpc.App/Platforms/Windows/WindowsContrastService.cs, companion/Tf3Drpc.App/Platforms/Windows/WindowsWindowService.cs, companion/Tf3Drpc.App/Platforms/Windows/WindowsPickerHandler.cs, companion/Tf3Drpc.App/Platforms/Windows/AutomationPeerUtils.cs]
last_reviewed: 2026-12-28
status: current
---

# Settings window

This page describes the settings window of the [companion app](005-overview.md): its placement, layout, theme, colours, pickers, accessibility and look on the Mac.
The window is only for the settings.
The tray / menu bar icon has "Language", "Settings…" and "Exit", and on the Mac "Open Data Folder"; closing the window keeps the app running.
On macOS the app menu's "Quit TF3-DRPC" (Cmd+Q), which Mac Catalyst shows while the window is focused, is replaced by a command with the same title and shortcut that leaves through `IAppLifecycleService`, like Exit; the system's own Quit would end the process without the exit steps.
The platform design is in [companion app platform](025-platform.md); what differs between Windows and macOS is in [Windows and macOS parity](../035-platform-parity.md).
Last checked on Windows on 2026-10-22 and on the Mac on 2026-10-24 with build 40425 of the game.

## Placement and size

- The window opens centred on the primary display, never on the nearest one or the one with the active app.
  On macOS the primary display is the one with the menu bar (`NSScreen.screens[0]`); `MacWindowService` centres the window in its visible frame itself, because AppKit's `center` uses the display of the active app.
- It opens at 520 × 780 and can't be made smaller than 400 × 500 (device-independent pixels).
- If the tray icon can't be created, the window is shown at start so the app stays reachable.
  The same happens when the data folder or the log folder can't be written, so the warning is seen.
- The sizes are the `SettingsWindow` constants of [AppConstants](../../../companion/Tf3Drpc.App/Constants/AppConstants.cs), used by the XAML and, on macOS, by `MacWindowService`, because Mac Catalyst ignores the XAML start size.

## macOS window behaviour

- [MacWindowService](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacWindowService.cs) takes over the AppKit window behind the MAUI window when it first appears (`NSWindowDidUpdateNotification`; at `SceneOnActivated` it doesn't exist yet), hides it, gives it the start size, centres it and points its close button at an action that only hides it.
- "Settings…" activates the app and brings the window to the front; macOS allows that activation only after a user action, such as the click in the menu bar.
- While the window is open the app has a Dock icon and is in Cmd+Tab, because nothing else finds a window behind another app.
  When it is closed, only the menu bar icon stays (`setActivationPolicy`).
  The policy changes before the window opens, because a later change makes macOS leave a full-screen Space.
  A second start makes the app active before it has the Dock icon, and the menu at the top then stays that of the app before.
  So `MacWindowService` activates the Dock for a moment, and macOS shows the menu of the app when it becomes active again.
- The game runs in a full-screen Space of its own, and macOS does not switch Spaces for a menu bar app, so the window moves to the active Space and may join a full-screen one (`collectionBehavior` `MoveToActiveSpace` and `FullScreenAuxiliary`); without that it opened on the desktop Space, unseen while the game was in front.
  Over the game it stays in front until it is closed, as an auxiliary window over a full-screen app does, even when the game is the active app again.

## XAML

The window, its size and its title bar are defined in [Views/SettingsWindow.xaml](../../../companion/Tf3Drpc.App/Views/Settings/SettingsWindow.xaml), the content in [Views/SettingsPage.xaml](../../../companion/Tf3Drpc.App/Views/Settings/SettingsPage.xaml).
C# is left only where XAML has no access (DI, the backdrop, the handlers, the colours of the moment, the screen reader, centring and hiding).
On Windows the title bar is MAUI's `TitleBar`, 32 high, with the tray icon, the app name and the version as subtitle.
macOS keeps its native title bar with the app name and the version as subtitle (`MacWindowService` sets the subtitle).

## Layout

From the top:

- Up to two red warnings: the settings aren't saved, because the data folder isn't writable or the last save failed; the log file can't be written.
- The game status.
- The [game build](#game-build), only while the log named it.
- The Discord connection and the preview (with the store button as a button-like frame when it is on).
- The settings: theme, language, preset, the custom templates with the placeholder list, the switch of the store button with its hint.
- At the bottom the plain buttons "GitHub" and "mod.io" on the left (untranslated because they are names; the tooltip shows the URL; they open the default browser through one `OpenUrl` command) and Exit on the right.

Further facts:

- The mod.io URL is `AppConstants.ModIoUrl`.
- A link the system won't open is logged as a warning, one that throws as an error; neither reaches the window.
- The `OpenUrl` command allows concurrent runs, because a command that disables its button while it runs makes WinUI move the keyboard focus to Exit.
- MAUI has no hyperlink control on every platform, and WinUI's `HyperlinkButton` alone would make the two platforms differ.
- Only the settings scroll, so the status stays visible at any size.

## Game build

The window shows the build of the game as "Transport Fever 3 · Build `<number>`".

- It helps with bug reports and costs no new read, because the app already follows the log, which names the build at every start.
- It is not translated, because the game shows `Build <number>` untranslated in every language.
- Discord does not get it, because it means nothing to others.

## Long texts

The header has its own height limit (240 device-independent pixels) and scrolls beyond it, so two warnings and long previews can't push the settings and Exit out of the minimum window.
The game status and the preview's first line, second line and tooltip show at most two lines each and end in an ellipsis.

## Theme

- The theme is a setting for this window only, because the window is the only surface of the app's own: the menus of the tray and the menu bar are drawn by the system and follow its setting.
- "Same as the system" is the default, so the setting changes nothing for a player who never opens the picker.
- The first picker, above the language, sets `Application.UserAppTheme`: "Same as the system" is `Unspecified`, so the window follows the system and its live switches; "Light mode" and "Dark mode" are `Light` and `Dark` whatever the system is set to.
- [ThemeService](../../../companion/Tf3Drpc.App/Services/Settings/ThemeService.cs) applies it at start, before the window is shown, and on every `SettingsChangedMessage`, in shared code on both platforms.
- The page's colours, the native controls, the title bar and on Windows the Mica backdrop follow it.
- On macOS the native title bar is AppKit's and doesn't follow `UserAppTheme`, so `MacWindowService` gives the window the Aqua or DarkAqua appearance, or none for "Same as the system", when it takes the window over and on each theme change (`RequestedThemeChanged`).
  Without it "Light mode" on a dark system drew a white title on a light bar.
- The tray and menu bar menus belong to the system and keep following it.

## Colours

- Each colour of the program's own stands in [CompanionApplication.xaml](../../../companion/Tf3Drpc.App/CompanionApplication.xaml) with a value for light and one for dark, and one of each for more contrast: the red of the warnings, the grey of the secondary text, the separator lines, the border of the preview button, and on the Mac the boxes and fields.
- [ColourService](../../../companion/Tf3Drpc.App/Services/General/ColourService.cs) puts the value that applies into the resources under the name of the colour, and the page takes it as a `DynamicResource`, so it follows the theme and the contrast while the app runs.
- While a contrast theme of Windows is on, text and lines take the text colour that the user chose and backgrounds the window colour ([WindowsContrastService](../../../companion/Tf3Drpc.App/Platforms/Windows/WindowsContrastService.cs)).
  The controls follow the contrast theme without help.
- While "Increase contrast" of macOS is on, the program's own set applies, with at least 7:1 ([MacContrastService](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacContrastService.cs)).
- Text, the border of the preview button and the border of a template field on the Mac keep their contrast against the backgrounds of both systems: 4.5:1 for text and 3:1 for the two borders.
  The separator lines and the borders of the boxes only decorate.

## Pickers

- The mouse wheel over a closed picker scrolls the settings instead of changing the theme, language or preset (a focused WinUI combo box would otherwise step through its items).
- Hovering an entry of the preset picker shows a tooltip with what that preset would put on Discord with the values the app already has, like the preview (Alternating: its three layouts).
- Both come from [WindowsPickerHandler.cs](../../../companion/Tf3Drpc.App/Platforms/Windows/WindowsPickerHandler.cs): its combo box attaches a tooltip to each entry as WinUI creates it, and asks the item for its text (`IDescribedOption`) when the tooltip opens; only `PresetOption` implements it.
- On macOS [MacPickerHandler](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacPickerHandler.cs) builds the pop-up button's menu again each time it opens (`UIControlEvent.MenuActionTriggered`) and gives each entry its item's description as `DiscoverabilityTitle`, which Mac Catalyst shows as the entry's tooltip, line breaks included.
  The tooltip follows the in-game date while the game runs.

## Accessibility

- The pickers, the three template entries and the switch have no text of their own, so each has an accessible name (`SemanticProperties.Description`, bound to the translated text of its label).
- The "GitHub", "mod.io" and Exit buttons are named by their text, and the first two have their URL as hint.
  MAUI finds that text through a type that Native AOT drops ([MauiButtonAutomationPeer](https://github.com/dotnet/maui/blob/11.0.0/src/Core/src/Platform/Windows/MauiButtonAutomationPeer.cs)), so [AutomationPeerUtils](../../../companion/Tf3Drpc.App/Platforms/Windows/AutomationPeerUtils.cs) keeps the type with `DynamicWindowsRuntimeCast`.
  Only the published app shows whether the names are there.
- The titles of the preview, the theme, the language and the preset are headings (`SemanticProperties.HeadingLevel`).
  They take the style `Emphasis`: semibold on Windows, bold on the Mac.
- Every interactive control has an `AutomationId`, for scripts: `ThemePicker`, `LanguagePicker`, `PresetPicker`, `DetailsEntry`, `StateEntry`, `HoverEntry`, `StoreButtonSwitch`, `RepositoryButton`, `ModIoButton` and `ExitButton`.
- A warning that appears is given to the screen reader once, and two that appear together as one message, because a second announcement would cut off the first.
  It waits while the window is hidden.
  A warning that went away and came back is announced again, and a refresh of the status announces nothing.
  The settings view model decides this and calls [ScreenReaderService](../../../companion/Tf3Drpc.App/Services/General/ScreenReaderService.cs) through `IScreenReaderService`.
- MAUI's `Announce` on Windows takes the first automation peer below the window's content and ends in a `NullReferenceException` without one, and WinUI creates a peer only when somebody asks for it.
  So `WindowsWindowService` reports the window as shown only once its content is loaded and `AutomationPeerUtils` has created a peer.
- On the Mac, MAUI announces only while VoiceOver runs.

## Backdrop

Mica on Windows 11 and Desktop Acrylic on Windows 10, in the light or dark variant of the chosen theme; the page itself is transparent so the backdrop shows through.

## macOS look

- The app runs in the Mac idiom (`UIDeviceFamily` 6), so UIKit draws macOS controls instead of scaled iPad ones.
- `MacPickerHandler` replaces MAUI's iPad control with a `UIButton` whose menu changes the selection, which is AppKit's pop-up button.
- [MacSwitchHandler](../../../companion/Tf3Drpc.App/Platforms/MacCatalyst/MacSwitchHandler.cs) gives the switch its sliding style, because UIKit draws a `UISwitch` as a check box in the Mac idiom unless it is told otherwise.
  It also keeps MAUI from painting a grey box around a switch that is off, which [a later version of MAUI](https://github.com/dotnet/maui/pull/40936) no longer does.
- The page groups its two areas in rounded boxes on a grey background, like System Settings, and the template fields get a rounded border, since MAUI's text field draws none in the Mac idiom; the separator lines are hidden.
- The styles are in [SettingsPage.xaml](../../../companion/Tf3Drpc.App/Views/Settings/SettingsPage.xaml) (`MacPage`, `MacGroup`, `MacField`), chosen per platform through typed `OnPlatform<T>` resources (`PageStyle`, `GroupStyle`, `FieldStyle`); on Windows the plain variants keep the layout unchanged.
