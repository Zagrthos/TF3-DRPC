---
title: C# rules of this project
type: rules
summary: The C# rules that only this project has, about the access of types, the settings of the analysers and the layout of a class.
audience: [agent, human]
covers: [.editorconfig]
last_reviewed: 2026-12-27
status: current
---

# C# rules of this project

These rules complete the general C# pages for the code in `companion/` and its tests.
What Native AOT asks for is in [Native AOT in this project](135-native-aot.md).

## Analysers

1. **An advisory for a package fails every build,** as [the general rule](120-csharp-json-aot-and-analysers.md#analysers-and-warnings) says.
   So a pull request can fail without a change of its own, and it then waits for the update of the package.
2. **A setting of this project stands below the line `# Shared settings: end` of [.editorconfig](../../.editorconfig), with its reason,** because the part above that line is general and its next version replaces it.

## Statements

1. **A `default` section that no value can reach throws an `UnreachableException`,** because the loop of the monitor catches and logs it, so a value that nobody thought of is seen.

## Types

1. **A type is `internal sealed` unless generated code needs it to be public,** which is only the application class of WinUI, because nobody outside uses our types and the trimmer removes more.
   A test class is the other exception and stays public, because [xUnit needs it](../200-development/045-test-strategy.md).
   CA1515 checks this in `Tf3Drpc.Core` too, through `output_kind` in [.editorconfig](../../.editorconfig).
2. **The app and the tests see the internal types of `Tf3Drpc.Core` through `InternalsVisibleTo`,** because a public type there would only exist for them.
3. **A class that only dependency injection or a framework creates stands between `#pragma warning disable CA1812` and its `restore`, with the reason and the date,** because the analyser sees no code that creates it.
4. **A test method with an internal type among its parameters is `internal`,** because the compiler refuses a public one, and xUnit finds it all the same.

## Layout

1. **The private fields of a class form one block without blank lines,** because they are read together.
2. **A view model, and a class of more than about 150 lines, groups its members in regions,** with a blank line around each `#region` and `#endregion`, because the outline then shows the parts of a long class.
3. **The lines after the first one of an expression body are indented one level below the arrow,** because they otherwise look like the next member.
