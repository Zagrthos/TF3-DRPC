---
title: Interface rules
type: rules
summary: The rules for every application with a window, on Windows and the Mac, about views, colours, text, dialogues, controls, settings, where it writes and how a change is validated.
audience: [agent, human]
last_reviewed: 2026-12-26
status: current
---

# Interface rules

These rules apply to an application with a window, whichever toolkit draws it, on top of the [C# rules for apps](140-csharp-apps.md).
The page of the toolkit adds what only that toolkit needs, and names its controls and properties.

## User interface

1. **The interface presents, and a service does the work.**
   A view holds the layout and the bindings, its view model the state and the commands, and a service everything that would be the same without a window, because only code without a window is easy to test and to use again.
2. **Every control without a visible text has a name for a screen reader,** and one in a row of a list names its item, such as "Delete preset Night", because "Delete" alone does not say what goes.
3. **Text has a contrast of 4.5:1, and large text and everything that is needed to see a control, its state or the meaning of a graphic 3:1,** in every theme, so that people with weak sight can use it.
   A control that is off is exempt.
4. **Colour is never the only sign of a state,** because not everybody sees the difference.
   An icon, a text or a shape says the same.
5. **Every action works [with the keyboard alone](https://learn.microsoft.com/en-us/windows/apps/develop/input/keyboard-interactions),** in the order of the layout and with a visible focus, because people without a pointer otherwise lose the function.
6. **The name for a screen reader does not say the kind of control, and a field with a visible label takes its name from it,** because the reader adds the kind itself, and a second text for one label drifts away from it.
7. **An action that deletes or overwrites data of the user for good asks first and names what is lost.**
   One that can be undone does not ask and offers the way back, because people stop reading a question that comes every time.
8. **An error with its details, a path, a version, an ID and an article can be selected and copied,** because users pass them on.
9. **The accent colour marks the important action and the state of a control and is never decoration,** because a colour that stands everywhere no longer shows what matters.
10. **A window works down to a width of 500 effective pixels, better 330, and to a height below 640,** because it otherwise fits no [zone beside another window](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/ui/apply-snap-layout-menu) and no small laptop at 150 %.
11. **An application for Windows has an icon file with at least 16, 24, 32, 48 and 256 pixels,** because Windows then only makes it smaller, which stays sharp.

Rules 2 to 6 hold for a new screen and for the part of an old one that a change touches.

## Views and view models

1. **What XAML can express is written in XAML:** layout, styles, visual states, animations, bindings and resources.
   Code-behind only starts what the XAML declares, such as an animation, and does what XAML cannot, so the look of a view is in one file.
2. **Code-behind wires events, routes keys and moves the focus,** because everything else belongs to [the view model or a service](#user-interface).
3. **A view model uses the [MVVM Toolkit](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/) and no other library of its kind,** because these rules then hold for it word for word, and it can move to another toolkit.
4. **State that follows from an `[ObservableProperty]` is also set where the value is loaded,** and not only in its `On<Property>Changed` method.
   The setter returns early when the value does not change, so loading a value that equals the default never calls the method.
5. **A property or a command that depends on another property is named at that property,** with `NotifyPropertyChangedFor` or `NotifyCanExecuteChangedFor`, because neither notices by itself that its condition changed.
6. **A recipient of messages derives from [`ObservableRecipient`](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/observablerecipient), registers in `OnActivated` and unregisters in `OnDeactivated`,** because one that nobody needs otherwise still gets messages.
   It reads the present state again when it is activated, because it missed the messages before.
   A service that lives as long as the application is active from its start to its end.
7. **With Native AOT a recipient registers each message by itself and does not call `base.OnActivated()`,** because the base method registers by reflection.
   - The override carries `RequiresUnreferencedCode` and `RequiresDynamicCode` like the base method, because the build otherwise reports IL2046 and IL3051.
   - One method of the project sets `IsActive` for all recipients and [suppresses](120-csharp-json-aot-and-analysers.md#analysers-and-warnings) IL2026 and IL3050 with this reason, so each warning is judged in one place.

   ```csharp
   [RequiresUnreferencedCode(RecipientActivation.Requirement)]
   [RequiresDynamicCode(RecipientActivation.Requirement)]
   protected override void OnActivated()
       => Messenger.Register<SettingsChangedMessage>(this);
   ```

## Start and errors

1. **The window is activated before slow work starts,** the host included, and shows a loading state until then, because [a program that shows nothing](https://learn.microsoft.com/en-us/windows/apps/develop/performance/app-startup-performance) looks broken.
2. **The body of an `async void` handler is in a `try` block that reports the error,** because an exception that leaves [such a method](250-csharp-async.md#signatures) ends the process.
3. **A command catches only an error that it can answer with a better message,** and leaves every other one to [the handler of the application](#desktop-applications).
   `FlowExceptionsToTaskScheduler` stays off, because the exception then no longer reaches that handler when it happens.

## Colours and text

1. **A resource that several pages use stands in the resources of the application, and one that a single page uses in that page,** a colour of the product included, because the start loads everything that the application holds.
   Each value is written once.
2. **A program starts with the theme of the system, and its settings offer "Light", "Dark" and "Use system setting", on every system,** because somebody may want this one program in another theme than the rest.
   The words are those of Windows itself.
3. **Text is aligned to the left,** because one edge guides the eye.
   Only a text below an icon or in an empty area is centred.
4. **A control with a text has no fixed height, and its text wraps or ends in an ellipsis,** because the user can choose larger text, and a translation is often longer than the English text.
5. **Distances are multiples of 4 pixels:** 8 between buttons and between a control and its header, 12 between a control and its label and between areas, and 16 from the edge to a text, because [equal gaps](https://learn.microsoft.com/en-us/windows/apps/design/basics/content-basics) show what belongs together.

## Dialogues

1. **A dialogue is for something that must be known, confirmed or answered before the work goes on.**
   A mistake in one field is shown beside the field, because the user corrects it there.
2. **Its first line says what it is about, and a title that asks fits the buttons.**
   The text below adds to the title and does not repeat it.
3. **Every dialogue has a safe button,** so there is always a way out that changes nothing.
4. **At most two more buttons name the action,** such as "Delete" and not "Yes" or "OK", because [an answer in words](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/dialogs-and-flyouts/dialogs) is understood without reading the text.
5. **The action is never the default button of a dialogue that deletes or overwrites,** because Enter must not destroy anything.
   On Windows the safe button is the default one there, and [on the Mac](#on-the-mac) none is.

## Controls

1. **Every interactive control has an automation id,** so that a tool finds it in every language.
   In the template of a row it has a bound [name](#user-interface) instead, because the same id would repeat in each row.
2. **A message that appears without a move of the focus is announced,** because a screen reader does not notice it otherwise.
3. **An animation that our code starts is skipped when the user has turned animations off in the system,** because movement makes some people unwell.
4. **A list over data that can grow has a bounded height, stands in no area that scrolls around it and creates only the items in view,** because it otherwise creates [every item at once](https://learn.microsoft.com/en-us/windows/apps/develop/performance/optimize-gridview-and-listview).
5. **An image that is shown much smaller than its source is decoded in the size that is shown,** above all in a list, because it otherwise keeps its full size in memory.

## Settings of the program

1. **The settings are the last entry at the bottom of the navigation, the page is at most 1000 to 1100 pixels wide, and it ends with a section about the program with its version,** because [users look for them there](https://learn.microsoft.com/en-us/windows/apps/design/app-settings/guidelines-for-app-settings).
2. **A setting applies when it changes, without a button to save,** so nobody loses a change by leaving the page.
   Where it needs a restart, the program says so and offers it.
   A page that edits the settings of another program is not meant.
3. **A new setting exists only where no default fits everybody,** and no header repeats the word "Settings".
   The choice of [light and dark](#colours-and-text) is such a setting in every program.
4. **A setting that is disabled says why in its description,** unless the reason is the switch directly above it, because a grey control without a reason looks like a fault.

## Desktop applications

These rules are the default of an application that a user unpacks and starts.
A project that decides otherwise says so in a page of its own, with the reason.

1. **The application writes only beside its executable, in folders that it owns,** so that it stays portable and deleting its folder removes everything.
   A page of the project lists the folders.
   On the Mac it writes into [the folders of the system](#on-the-mac) instead.
2. **It refuses to run elevated, and decides that before it writes anything,** because everybody who can write beside the executable can change the files that it would then read with the rights of an administrator.
   The start shows the refusal and ends, without a log file, a setting or a folder.
3. **A second start hands over to the first one and ends,** because two instances write the same files.
4. **The clean-up of old logs deletes only files that the application wrote itself,** by their name and directly in its log folder.
   It follows no link, because a link leads the deletion to another folder, and it skips a file that cannot be deleted.
5. **All state is saved while the user works, the size and the place of the window included, and never only when the window closes,** because a crash, an update or a power cut ends the process without a closing event.
6. **A handler for the whole application reports an exception that nobody caught.**
   Where a command failed, the application keeps running, because the user can go on with everything else.
7. **A timer that only feeds the window stops or slows down while the window is hidden or inactive,** because the program that the user works with needs the power.
8. **The view models, and the services that need nothing of the system, stand in a library project without the framework of the interface,** and the tests use that project, because [most types of an interface](https://learn.microsoft.com/en-us/windows/apps/develop/testing/) work only on the thread of a running application.

## On the Mac

These rules apply to an application that runs on the Mac.
It has the same views and texts as on Windows, and only what stands here differs.

1. **The texts of the menu bar use Title Case, such as "Check for Updates…", and every other text stays in [sentence case](050-writing-style.md#interface-text),** because the menus of all programs stand in the same place there, and a different one is seen at once.
   Their keys start with `MacMenu`, which the rule `sentence-case` of [the conventions check](../500-operations/010-text-checks.md#the-conventions-check) leaves out.
2. **The menu bar has the menu of the application, File where the program opens files, Edit, View, Window and Help, in this order,** because [people know it](https://developer.apple.com/design/human-interface-guidelines/the-menu-bar), and the toolkit otherwise puts a menu of its own there.
   The first menu starts with "About" and the name of the program, followed by "Settings…", and Window holds "Minimise" and "Zoom" also in a program with one window.
   Every command with a shortcut is in a menu, and an item that cannot be used now is disabled and not hidden.
   A program that shows only an icon in the menu bar has none of this.
3. **"Settings…" and Command with comma open the page of the settings in the main window, and open that window first when it is closed,** because people look for them there.
   Apple asks for a window of its own, but one page serves both systems.
4. **A shortcut takes its main key from the system, Command on the Mac and Control on Windows, and no view writes Control directly,** because nobody looks for a shortcut with Control on a Mac.
   Command with comma, Q, W, M and H [keep their meaning](https://developer.apple.com/design/human-interface-guidelines/keyboards), also in a program with one window.
5. **The safe button of a dialogue is called "Cancel" and stands on the left, the action stands on the right, and a dialogue that deletes or overwrites has no default button,** because [people expect them there](https://developer.apple.com/design/human-interface-guidelines/alerts), and Enter still destroys nothing.
   Escape cancels on both systems.
6. **The normal text has 13 points and none is smaller than 12, in the font of the system, and a control is at least 28 by 28 points large,** so that people [can read and hit it](https://developer.apple.com/design/human-interface-guidelines/accessibility).
7. **While the user asks the system for more contrast, the program shows a set of colours of its own with at least 7:1,** once for light and once for dark, because the Mac has no contrast theme whose colours it could take.
8. **The icon is a square without rounded corners, drawn at 1024 by 1024 pixels, and ships as an `.icns` file with 16 to 512 points, each also in double size,** because the system cuts the corners itself, and this file works with every way to build.
   The format of the Icon Composer comes in addition where the build has Xcode.
9. **The program writes only into folders with its bundle identifier in `~/Library/Application Support`, and in `~/Library/Caches` what it can make again,** because a changed file inside the `.app` breaks its signature, and [a program that was only downloaded](https://developer.apple.com/library/archive/technotes/tn2206/_index.html) runs from a place where nothing can be written.
   It finds them through the system and never from its own place.
   A menu item or a button opens the folder, and the README says which folders to delete, because deleting the program leaves them behind.
10. **The `.app` is signed ad hoc, from the inside to the outside and after its last file has changed,** because the Mac [starts no unsigned program](https://developer.apple.com/documentation/macos-release-notes/macos-big-sur-11_0_1-universal-apps-release-notes) for its own processors.
    Such a signature does not satisfy Gatekeeper, so the README and the notes of the release say [how to open the program the first time](https://support.apple.com/guide/mac-help/open-a-mac-app-from-an-unknown-developer-mh40616/mac).
11. **It also refuses to run with the rights of an administrator,** because [nobody can vouch for all the libraries](https://developer.apple.com/library/archive/documentation/Security/Conceptual/SecureCodingGuide/Articles/AccessControl.html) that an interface loads.
12. **It shows its window when the user clicks its icon again, and still looks for a first instance itself,** because the Finder brings the running program to the front, but a start from the command line goes around the Finder.
13. **The `Info.plist` lists every language of the program in `CFBundleLocalizations` and the source language in `CFBundleDevelopmentRegion`,** and a new language is added there in the same change, because the menus and dialogues of the system otherwise stay in one language.

## Validating a change of the interface

1. **Run the application and use what you changed.**
   A build does not show a binding that fails, a resource that is missing or a text that is cut off.
   The pull request says what was tried and what was not, and shows [the screenshots](040-commits-and-prs.md#reports).
2. **Look at the light and the dark theme and at one for high contrast, and at a small and a large window,** because most faults of a layout are visible only in one of them.
3. **Go through the main uses of a new or changed screen with the keyboard alone, with an inspector and with the screen reader, each time,** because a missing name and a wrong order show only there.
   On Windows these are [Accessibility Insights](https://accessibilityinsights.io/docs/windows/overview/) and Narrator, and on the Mac the Accessibility Inspector and VoiceOver.
4. **Look at a changed layout once with a larger text size,** because a clipped text shows only then.
5. **Stop only the process of your own build, by its id and never by its name,** because another build of the application can run beside it.
