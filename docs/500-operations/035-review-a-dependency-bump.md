---
title: Review a dependency bump
type: runbook
summary: The commands and steps of this repository for the review of a release of a dependency, from the release notes to the validation beyond the local check.
audience: [agent, human]
covers: [Directory.Packages.props, Shared.Packages.props, global.json, scripts/tool-pins.json, scripts/tool-pins-project.json, .github/workflows/**, .github/codeql/codeql-config.yml, .github/dependabot.yml]
last_reviewed: 2026-12-27
status: current
---

# Review a dependency bump

Use this runbook for the commands of the skill [review-dependency-release](../../.agents/skills/review-dependency-release/SKILL.md), whenever a dependency has a new release or Dependabot opens a pull request for one.
Follow it from the top and skip no check.

**Last run:** 2026-12-27 for the .NET SDK 11.0.101 with its workload set ([pull request](https://github.com/Zagrthos/TF3-DRPC/pull/41)).

## Before you start

- Read [AGENTS.md](../../AGENTS.md), [CI and the workflows](005-ci.md) and the [facts for the review](../400-reference/055-dependency-review.md).
- Run every command from the root of the repository.

## Where the release notes are

1. Find the notes of every version in the range:
   - MAUI and the .NET SDK have release notes in the repositories `dotnet/maui` and `dotnet/core`.
   - The Windows App SDK has its notes on Microsoft Learn.
   - The other packages, the tools and the actions publish releases or a changelog in their repository.

   **Expect:** notes for every version in the range, not only for the newest one.
   **Otherwise:** compare the tags of the repository for a version without notes.
2. List the versions of a package:

   ```bash
   curl -s https://api.nuget.org/v3-flatcontainer/<id in lower case>/index.json
   ```

   **Expect:** a list of every version.
   **Otherwise:** the name is wrong, or the package comes from another registry.

## Move a pin of a tool

[`scripts/tool-pins-project.json`](../../scripts/tool-pins-project.json) holds the tools of this project and [`scripts/tool-pins.json`](../../scripts/tool-pins.json) the general ones, which come with their next version ([the pinned tools](170-pinned-tools.md)).
The project pins no tool of its own today, so a pin that the first step marks with `(general)` waits for that version, and only a pin in the project file moves here.

1. List the pins that are behind:

   ```bash
   pwsh scripts/Update-ToolPin.ps1 -Check
   ```

   **Expect:** one line for each pin that is behind, with the page of the release, and the count.
   **Otherwise:** `Failed:` names the request that gave no answer, so sign in with `gh auth login` when the limit is reached.
2. For a pin in the project file, read the notes of the versions in between, then move it:

   ```bash
   pwsh scripts/Update-ToolPin.ps1 -Tool <tool>
   ```

   **Expect:** `<tool>: <old version> to <new version> in scripts/<file>.`
   **Otherwise:** nothing is written.
   `It moves only with -General` means that the pin is a general one, so leave it.
   Run it again after a checksum mismatch, and leave the pin alone when the mismatch stays.

## Placement

1. Find where the package sits and which version is resolved:

   ```bash
   git grep -n "<package>" -- "*.props" "*.csproj"
   dotnet package list --project TF3-DRPC.slnx --include-transitive
   dotnet nuget why TF3-DRPC.slnx <package>
   ```

   **Expect:** the pin, the version and the chain that brings it.
   **Otherwise:** nothing resolves the package, so nothing here uses it, and the report says so.
2. List the advisories:

   ```bash
   dotnet package list --project TF3-DRPC.slnx --vulnerable --include-transitive
   ```

   **Expect:** no vulnerable package.
   **Otherwise:** raise the package before the change merges.
3. List the deprecated packages, because the advisories hold only weaknesses that are known:

   ```bash
   dotnet package list --project TF3-DRPC.slnx --deprecated
   ```

   **Expect:** no deprecated package.
   **Otherwise:** the package gets a replacement or an issue.

## Inventory

1. Find what the repository uses of the dependency:

   ```bash
   git grep -n -E "<namespace, type, option or command of the dependency>" -- companion scripts tools .github
   ```

   **Expect:** the files, options and members that use it.
   **Otherwise:** nothing uses it, so say so and stop.
2. Read the place where it is used most:
   - **MAUI and the Windows App SDK:** [`companion/Tf3Drpc.App/`](../../companion/Tf3Drpc.App), above all the targets in the project file and `Platforms/`.
   - **WinUIEx:** [`companion/Tf3Drpc.App/Platforms/Windows/WindowsTrayService.cs`](../../companion/Tf3Drpc.App/Platforms/Windows/WindowsTrayService.cs).
   - **CommunityToolkit.Mvvm:** the view models, and what its generator writes for them.
   - **An analyser:** [`.editorconfig`](../../.editorconfig), because a new rule can turn a build red.
   - **NReco.Logging.File:** the set-up of the log in `companion/Tf3Drpc.App/`.

   **Expect:** a list of the members, options and rules in use, to hold against the release notes.
   **Otherwise:** for a dependency that the list does not name, read the files of step 1.

## Workarounds

1. List what the repository carries because of a dependency:

   ```bash
   git grep -n -i -E "hack|workaround|until .* (fixed|released)|github\.com/[^ ]+/(issues|pull)/[0-9]+" -- companion scripts tools .github
   ```

   **Expect:** the hits, each with a reason or a removal condition.
   **Otherwise:** a hit without a reason is a finding of its own.
2. Compare the [known workarounds](../400-reference/055-dependency-review.md#workarounds) with the release.

   **Expect:** no removal condition is met.
   **Otherwise:** remove the workaround and its row in a pull request of its own, and prove that its case works without it.

## Apply

1. Apply what fits the repository, by these rules:
   - **Dependabot branch:** merge `main` into it first.
     When the diff shows a whole file as changed, `git add --renormalize <file>` stores it with the line endings of [`.gitattributes`](../../.gitattributes).
   - **New package:** pin it where [Placement](../400-reference/055-dependency-review.md#placement) says, check its licence and its own dependencies, and name it as a call-out in the pull request ([framework first](../000-handbook/010-working-rules.md#framework-first)).
   - **Changelog:** a new version gets an entry only when a player notices it, such as a corrected fault or a smaller download.

   **Expect:** the diff holds only what a finding of the review asks for.
   **Otherwise:** move the rest to a pull request of its own.
2. Change a version only on request, together with the dependencies that move with it.

   **Expect:** the restore succeeds, and step 1 of [Placement](#placement) shows the new version.
   **Otherwise:** another package holds the old version back.

## Validation

1. Push the branch, open its pull request and wait for [the checks](005-ci.md#the-gate-of-main), which run the [local check](030-local-check.md) on GitHub:

   ```bash
   gh pr checks <number> --watch
   ```

   **Expect:** every check passes.
   **Otherwise:** fix the finding that the failed step names.
2. Check what the local check does not:
   - For a package that the app ships, [publish](../200-development/025-build-and-publish.md) the base branch and the branch, and compare the files and the size.
   - Start the published app, open the settings window, change the language, and look at the status in Discord ([manual test](015-manual-test.md)).
     Its log is in the `logs` folder of its [data folder](../400-reference/companion/045-portable-operation.md#where-the-data-folder-is).
   - For an action, name the workflows that use it and did not run.

   **Expect:** no new warning, and only differences that the release explains.
   **Otherwise:** fix the finding, or keep the old version and give the reason in the report.
3. Name in the report which of these ran, on which system, and what was not verified.

   **Expect:** every check of step 2 is named as passed or as not run.
   **Otherwise:** run what is missing, or say why it cannot run here.

## Afterwards

- Update the document that lists the version or the fact, and the **Last run** line of this runbook.
