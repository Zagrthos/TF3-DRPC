# TF3-DRPC

TF3-DRPC shows a Transport Fever 3 game in the Discord status of the player.
It has two parts: a game mod in Lua that writes the state of the game to the game log ([`mod/`](mod)), and a portable companion app with .NET MAUI and Native AOT for Windows and the Mac that reads the log and talks to Discord ([`companion/`](companion)).
The tests are in [`tests/`](tests), and the tools are in [`tools/`](tools) and [`scripts/`](scripts).

## Source of truth

This is the guide for contributors and coding agents, and [CLAUDE.md](CLAUDE.md) and [.github/copilot-instructions.md](.github/copilot-instructions.md) only lead here.
When the code and a document disagree, trust the code and correct the document that owns the fact, and this file where it repeats it.

## Quick reference

Run every command from the root of the repository.

- Push with a plain `git push`: GitHub Actions runs the checks that the change needs on the pull request ([the gate](docs/000-handbook/045-git-workflow.md#the-gate)).
- Once in each clone: `git config core.hooksPath .githooks`
- Build the app: `dotnet build TF3-DRPC.slnx`
- Test the app: `dotnet test TF3-DRPC.slnx`
- Publish the app: `dotnet publish companion/Tf3Drpc.App/Tf3Drpc.App.csproj -c Release -r win-x64`, on a Mac with `-r maccatalyst-arm64` ([build and publish](docs/200-development/025-build-and-publish.md)).
- Link the mod into the game: `pwsh tools/install-mod.ps1` ([work on the mod](docs/200-development/035-mod-development.md)).
- Build the zip of a release: `pwsh tools/build-release.ps1`
- Check the documents: `pwsh scripts/Test-Documentation.ps1`, with `-WriteIndex` to generate the index ([rules](docs/000-handbook/030-documentation.md)), and `pwsh scripts/Test-ProjectText.ps1` ([what it finds](docs/000-handbook/035-documentation.md#the-check-of-this-project)).

## Hard rules

- Everything here is public: no secret, no name of a person, an account or a computer, and a placeholder for each local path ([personal data](docs/000-handbook/035-documentation.md#personal-data)).
- A vulnerability and how it can be used stay out of the repository, its commits and its pull requests ([security policy](SECURITY.md)).
- The app writes only into its own data folder ([portable app](docs/000-handbook/145-portable-app.md)).
- The app and `Tf3Drpc.Core` use nothing that Native AOT cannot compile ([Native AOT](docs/000-handbook/120-csharp-json-aot-and-analysers.md#native-aot-and-trimming), [in this project](docs/000-handbook/135-native-aot.md)).
- A change adds no warning of the build, the analysers or the publish ([validation](docs/000-handbook/055-validation.md)).
- The mod reads each value of the game in its own `pcall` and calls only the documented functions of Transport Fever 3 ([Lua rules](docs/000-handbook/125-lua.md#reading-the-game)).
- Work on the mod or on a new build of the game starts with the update of the skill `tf3-modding` ([the modding skill](docs/000-handbook/045-git-workflow.md#the-modding-skill)).
- A key of the status line that changes its meaning raises `v` ([Lua rules](docs/000-handbook/125-lua.md#writing-to-the-log)).
- A pull request says what was not checked, such as the other system ([validation](docs/000-handbook/055-validation.md)).
- A change of scope needs the owner's answer, and pushes, merges and releases follow the standing permission ([scope](docs/000-handbook/010-working-rules.md#scope-and-decisions), [reviews and merges](docs/000-handbook/010-working-rules.md#reviews-and-merges)).

## Review guidelines

No check enforces these, so every reviewer reports a breach ([code review](docs/000-handbook/060-code-review.md#review-guidelines)).

- A file does one job ([one job per file](docs/000-handbook/070-code-layout.md#one-job-per-file)).
- A comment says only what the code cannot ([comments](docs/000-handbook/050-writing-style.md#comments)).
- A resource that must be released before the code after it gets a block of its own ([resources](docs/000-handbook/070-code-layout.md#resources)).
- No code rebuilds what the framework, a package in use or this repository already offers ([framework first](docs/000-handbook/010-working-rules.md#framework-first)).
- A test finds a mistake that no other test finds ([only the tests that are needed](docs/000-handbook/070-code-layout.md#only-the-tests-that-are-needed)).
- What the log or another mod wrote is outside input, also when it looks like our own line ([outside input](docs/000-handbook/080-security.md#outside-input)).
- What XAML can express stands in XAML ([interface rules](docs/000-handbook/490-interface-rules.md#views-and-view-models)).

## Documentation map

The [documentation index](docs/README.md) lists every document, and the [handbook overview](docs/000-handbook/000-overview.md) says which page to read for which task.
The [repository map](docs/000-handbook/005-repository-map.md#what-to-read-for-the-tasks-of-this-project) says what to read before you change a certain file.

Trust this guide for the conventions of the whole repository.
Search further when a task needs a detail of the implementation, an instruction looks out of date, or an error is not described.

## Agent skills

The [skills index](.agents/skills/README.md) lists the skills of this repository and what each one does.
The skill for the mod, [tf3-modding](.claude/skills/tf3-modding/SKILL.md), has its own place, because it is [a copy of a published package](docs/000-handbook/045-git-workflow.md#the-modding-skill).
