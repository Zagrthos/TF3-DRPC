# Contributing to TF3-DRPC

Thank you for wanting to help with TF3-DRPC, which shows a Transport Fever 3 game in the Discord status of the player.
This guide takes you from an idea to a merged pull request, one step at a time.
Each step links the page of the [handbook](docs/000-handbook/000-overview.md) that owns its rule and the reason for it, so you can read as much as you need.

Everyone who takes part follows the [code of conduct](CODE_OF_CONDUCT.md).

## Ways to help

| You want to | Do this |
|---|---|
| Get help | Look at [Troubleshooting](docs/300-guides/troubleshooting.md) first, then open a [bug report](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=10-bug-report.yml) |
| Report something that does not work | Fill in the [bug report](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=10-bug-report.yml) |
| Suggest something new | Fill in the [feature request](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=20-feature-request.yml) |
| Report a page that is wrong, missing or unclear | Fill in the [documentation form](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=30-documentation.yml) |
| Correct a text of the app in your language | Fill in the [translation form](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=40-translation.yml). The texts in the 12 languages other than English were translated by a machine, so a native speaker helps a lot |
| Report a vulnerability | Follow the [security policy](SECURITY.md), never a public issue |
| Change the code or the documents | Read on |

## Before you start

- **Pick or open an issue first.**
  The [open issues](https://github.com/Zagrthos/TF3-DRPC/issues) list the work that is planned.
  Say in the issue that you would like to take it.
  For anything beyond a small fix, wait for the maintainer's answer, because a change of scope needs one ([working rules](docs/000-handbook/010-working-rules.md#scope-and-decisions)).
- **Know what the project promises.**
  The [hard rules](AGENTS.md#hard-rules) list it in one line each.
- **Everything here is public.**
  Remove your user name, account IDs and other personal details from each log and picture before you share it ([personal data](docs/000-handbook/035-documentation.md#personal-data)).
- **A coding assistant** reads [AGENTS.md](AGENTS.md) before it starts.

## Set up once

1. Fork the repository and clone your fork.
2. Install what the [set-up](docs/200-development/005-setup.md) lists, on a Mac also what the [set-up of a Mac](docs/200-development/015-setup-macos.md) adds, and [what the hooks and the checks need](docs/500-operations/050-hooks.md#what-a-computer-needs).
3. Switch on the Git hooks of the repository, which check every commit:

   ```bash
   git config core.hooksPath .githooks
   ```

4. Build and test once, so you know that your machine is ready:

   ```bash
   dotnet build TF3-DRPC.slnx
   dotnet test TF3-DRPC.slnx
   ```

For the mod you need no build, only the game ([work on the mod](docs/200-development/035-mod-development.md)).

## Make your change

1. Create a branch named after the task ([pull requests](docs/000-handbook/040-commits-and-prs.md#pull-requests)):

   ```bash
   git checkout -b <area>/<issue>-<short-name>
   ```

2. Find the pages for the files that you change in the [repository map](docs/000-handbook/005-repository-map.md#what-to-read-for-the-tasks-of-this-project).
   The rules that are missed most often:

   - Search the framework, the packages in use and this repository before you write a helper ([framework first](docs/000-handbook/010-working-rules.md#framework-first)).
   - Write British English without em dashes, also in comments ([writing style](docs/000-handbook/050-writing-style.md)).
   - Use nothing in the app that needs reflection, because the published program cannot run it ([Native AOT](docs/000-handbook/120-csharp-json-aot-and-analysers.md#native-aot-and-trimming)).
   - Read each value of the game in a `pcall` of its own ([Lua rules](docs/000-handbook/125-lua.md#reading-the-game)).

3. Add or change the tests that prove your change, and try it with the game and Discord when the behaviour changes ([validation](docs/000-handbook/055-validation.md)).
4. Update the documents that describe what you changed ([the documentation pass](docs/000-handbook/030-documentation.md#after-every-change)).
   A change that a player notices also gets an entry under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md).
5. Commit with a short imperative subject in British English of at most 72 characters.
   A commit names only human authors, so leave out every line that a coding assistant adds about itself ([attribution](docs/000-handbook/040-commits-and-prs.md#attribution)).

## Check and push

Push your branch with `git push`.
GitHub Actions then checks your pull request and builds and tests it on Windows and on a Mac, and its result decides ([the gate](docs/000-handbook/045-git-workflow.md#the-gate)).

You find a mistake sooner when you run what is quick before the push:

- The Git hooks, which check every commit once they are switched on
- `dotnet test TF3-DRPC.slnx` for a change of the app
- `pwsh scripts/Test-Documentation.ps1` and `pwsh scripts/Test-BritishSpelling.ps1` for a change of the documents

## Open the pull request

1. Open the pull request against `main`, fill in the sections of the template and delete *Call-outs* when nothing applies ([pull requests](docs/000-handbook/040-commits-and-prs.md#pull-requests)).
   Its title is written like a commit subject, because it becomes the subject of the one commit on `main`.
   Say under *Validation* what you tried with the game and what you could not try, such as the other system.
2. Wait for the checks and push a fix when one fails.
3. Answer every finding of the review: fix a real one, and say why a false one is false ([code review](docs/000-handbook/060-code-review.md)).
4. The maintainer reviews the change and merges it by squash.

## After the merge

Your first merged pull request adds you to [CONTRIBUTORS.md](CONTRIBUTORS.md), in the same pull request or by the maintainer right after.
Thank you for your contribution.

## Where to find things

| You look for | Read |
|---|---|
| Every document of the repository | The [documentation index](docs/README.md) |
| Which rules apply to a change | The [handbook overview](docs/000-handbook/000-overview.md) |
| How the project works and why | The [overview of the architecture](docs/100-architecture/005-overview.md) |
| Where something lives in the code | The [repository map](docs/000-handbook/005-repository-map.md) and the [projects of the app](docs/400-reference/companion/035-projects-and-build.md) |

## The licence of your contribution

Your contribution is released under the licence of the project, which is in [LICENSE](LICENSE).
