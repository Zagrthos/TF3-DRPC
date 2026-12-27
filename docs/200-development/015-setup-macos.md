---
title: Set up a Mac
type: guide
summary: The extra steps of the set-up on a Mac.
audience: [agent, human]
covers: [companion/global.json, companion/Tf3Drpc.App/Tf3Drpc.App.csproj, .gitattributes, tools/test-run/.swift-format, tools/test-run/tf3mac.swift]
last_reviewed: 2026-12-24
status: current
---

# Set up a Mac

The steps a Mac needs on top of [setting up a development machine](005-setup.md).

## Steps

### Install the .NET SDK with Homebrew

Use the Homebrew formula, not the `dotnet-sdk` cask:

```sh
brew install dotnet
```

The formula's SDK lives in `/opt/homebrew` and keeps its workloads in `~/.dotnet`, so no command needs `sudo`.
Switching from the cask leaves the new SDK without any workloads, and every restore fails until the workloads are installed.
A `brew upgrade` that brings a new SDK feature band needs them installed again.

### Install the workloads

Install the pinned workload set and the Mac Catalyst workload from a folder outside the repository, because `dotnet workload` refuses `--version` inside a folder whose `global.json` already pins one.
The version is `sdk.workloadVersion` in [companion/global.json](../../companion/global.json):

```sh
cd ~
dotnet workload update --version <workload version>
dotnet workload install maui-maccatalyst --version <workload version>
```

`dotnet workload list` then shows that workload version and `maui-maccatalyst`.
When it reports the version as not found, another SDK, such as one in `~/.dotnet`, may come first in `PATH` and hide the Homebrew one.
`which dotnet` shows which one runs.

### Install Xcode and select it

Install the Xcode version the Mac Catalyst SDK was made for (Xcode 27.2 for the .NET 11 GA workload set) and select it:

```sh
sudo xcode-select -s /Applications/Xcode_27.2.app
```

The SDK refuses any other major or minor version with error `E0191`.
When `global.json` moves, check `RecommendedXcodeVersion` of the new SDK.

### Make git write CRLF

Do this once per clone, with a clean working tree.

> [!WARNING]
> The last command discards every uncommitted change in the working tree.

```sh
git config core.autocrlf false
git config core.eol crlf
rm .git/index && git checkout HEAD -- .
```

macOS's `/etc/gitconfig` sets `core.autocrlf=input`, which checks text files out with LF, while [.editorconfig](../../.editorconfig) asks for CRLF.
C# files are CRLF in any case, and Swift sources stay LF, because [.gitattributes](../../.gitattributes) says so.
`swift-format` misreads CRLF ([tools/test-run/.editorconfig](../../tools/test-run/.editorconfig)).

### Allow the test-run scripts

For the scripts in [tools/test-run/](../../tools/test-run/README.md), install `pwsh` and the Xcode command line tools.
Give the app that runs them (Terminal, VS Code) Accessibility and Screen Recording in System Settings → Privacy & Security.

## Check the result

The Mac Catalyst app builds:

```sh
cd companion
dotnet build TF3-DRPC.slnx
```

The app project picks its target by the host (`net11.0-maccatalyst` on macOS, `net11.0-windows10.0.19041.0` on Windows).
So a Mac never builds the Windows target, and a pull request from a Mac says that Windows wasn't checked.

## Formatting the Swift helper

[tf3mac.swift](../../tools/test-run/tf3mac.swift) is formatted with `swift-format` by [.swift-format](../../tools/test-run/.swift-format) (4 spaces, 140 characters).
Without the standalone tool, the toolchain does the same:

```sh
swift format --configuration tools/test-run/.swift-format -i tools/test-run/tf3mac.swift
```
