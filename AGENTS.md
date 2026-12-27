# Repository Guidelines

TF3-DRPC shows a Transport Fever 3 game in the player's Discord status.
It has two parts: a game mod that writes the game state to the game log, and a portable companion app for Windows and macOS that reads the log and talks to Discord.

This file is the entry point for coding agents: the rules that hold for every change, and where to read before you touch a part.
[CLAUDE.md](CLAUDE.md) only points here.
When the code and a document disagree, inspect the code and correct the document.

## Every change

- Read the rows of [Before you change](#before-you-change) that match the files you touch, before you edit them.
- Pass the [docs gate](docs/000-handbook/035-documentation.md#docs-gate) before every commit: it ends when `pwsh ./tools/docs/Test-Docs.ps1 -Base origin/main` reports no errors.
- A change adds no build, analyser, trim or AOT warning.
- The app and `Tf3Drpc.Core` follow the [Native AOT rules](docs/000-handbook/135-native-aot.md): loops in place of LINQ, compile-time metadata in place of reflection, source generators for JSON, logging and regular expressions.
- The app writes only into its `DATA/` folder ([portable app](docs/000-handbook/145-portable-app.md)).
- Before any work on the mod or on a new game build, update the `tf3-modding` skill when it is outdated ([the TF3 modding skill](docs/000-handbook/045-git-workflow.md#the-tf3-modding-skill)).
- The mod reads every game value inside its own `pcall` and calls only the documented TF3 API ([Lua style](docs/000-handbook/125-lua.md)).
- Everything in the repository is public: placeholders for local paths, no personal or machine details ([SECURITY.md](SECURITY.md#keeping-personal-data-out)).
- Security reviews, vulnerability details and their reproductions stay out of the repository, its commits and its pull requests; ask the maintainer before anything of the kind is published ([SECURITY.md](SECURITY.md#security-reviews)).
- Prose, documents and commit messages are in British English ([written content](docs/000-handbook/155-texts-and-translations.md)).
- Commits and pull requests carry no AI attribution: no `Co-Authored-By` trailer for an AI model and no "Generated with" line ([commits and pull requests](docs/000-handbook/045-git-workflow.md)).
- The commit or pull request names what wasn't verified, for example the other platform.

## Before you change

| Files | Read first |
|---|---|
| `companion/**/*.cs` | [C# style](docs/000-handbook/115-csharp.md), [Native AOT](docs/000-handbook/135-native-aot.md), [architecture patterns](docs/000-handbook/105-architecture-patterns.md), [companion architecture](docs/400-reference/companion/015-architecture.md) |
| `companion/**/*.xaml` | [architecture patterns](docs/000-handbook/105-architecture-patterns.md#xaml-first), [settings window](docs/400-reference/companion/065-settings-window.md) |
| `companion/**/*.resx` | [written content](docs/000-handbook/155-texts-and-translations.md), [texts and languages](docs/400-reference/presence/015-texts-and-languages.md) |
| `companion/Tf3Drpc.Core/Presence/**`, `companion/Tf3Drpc.Core/Settings/**` | [presets and templates](docs/400-reference/presence/005-presets-and-templates.md), [settings file](docs/400-reference/companion/075-settings-file.md) |
| `companion/Tf3Drpc.Core/GameLog/**`, `companion/Tf3Drpc.Core/State/**` | [the game log](docs/400-reference/025-game-log.md), [game states](docs/400-reference/companion/085-states.md) |
| `companion/Tf3Drpc.Core/Discord/**` | [Discord connection](docs/400-reference/companion/095-discord-connection.md) |
| `companion/Tf3Drpc.App/Platforms/**` | [companion app platform](docs/400-reference/companion/025-platform.md), [Windows and macOS parity](docs/400-reference/035-platform-parity.md), [single instance](docs/400-reference/companion/055-single-instance.md) |
| project and build files in `companion/` | [build and publish](docs/200-development/025-build-and-publish.md), [build pitfalls](docs/600-knowledge/005-build-pitfalls.md), [projects and build setup](docs/400-reference/companion/035-projects-and-build.md) |
| `companion/Tf3Drpc.Core.Tests/**` | [testing strategy](docs/200-development/045-test-strategy.md) |
| `mod/**` | [Lua style](docs/000-handbook/125-lua.md), [the mod](docs/400-reference/mod/005-mod.md), the `tf3-modding` skill |
| the status line, on either side | [the status line](docs/400-reference/mod/015-status-line.md) (raise `v` when a key changes meaning) |
| `.github/workflows/**`, `tools/build-release.ps1` | [CI and releases](docs/500-operations/005-ci.md) |
| `tools/test-run/**` | [scripted test runs](docs/500-operations/065-scripted-runs.md), [calibrate the test-run scripts](docs/500-operations/055-calibration.md) |
| any Markdown file | [documentation guide](docs/000-handbook/035-documentation.md) |

## Commands

From `companion/`, where `global.json` and the solution are:

```sh
dotnet build TF3-DRPC.slnx
dotnet test TF3-DRPC.slnx
dotnet publish Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r win-x64   # -r maccatalyst-arm64 on macOS
```

From the repository root: `pwsh ./tools/install-mod.ps1` links the mod into the game, `pwsh ./tools/build-release.ps1` builds the release zip, and `pwsh ./tools/docs/Test-Docs.ps1` checks the documents.
Details and traps: [build and publish](docs/200-development/025-build-and-publish.md), [build pitfalls](docs/600-knowledge/005-build-pitfalls.md), [set up a Mac](docs/200-development/015-setup-macos.md).

## Where things are

- [docs/README.md](docs/README.md): every document.
- [docs/000-handbook/005-repository-map.md](docs/000-handbook/005-repository-map.md): what each folder is for.
- [docs/400-reference/015-status.md](docs/400-reference/015-status.md): the project's state, known limits and to-dos.
- [docs/000-handbook/045-git-workflow.md](docs/000-handbook/045-git-workflow.md): commits, pull requests and `gh stack`.
