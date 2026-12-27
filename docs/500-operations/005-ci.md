---
title: CI and releases
type: reference
audience: [contributor, maintainer, agent]
area: [tools]
covers:
  - .github/workflows/**
  - .github/codeql/**
  - tools/build-release.ps1
  - tools/new-third-party-notices.ps1
last-reviewed: 2026-12-24
---

# CI and releases

The GitHub Actions workflows in `.github/workflows/` and the release they publish.
Every action is pinned to a commit hash.
The repository's Actions settings require that pinning and allow only actions owned by GitHub or by verified creators, plus the pattern `lycheeverse/lychee-action@*`; a workflow that uses any other action fails at startup until its pattern is added there (Settings → Actions → General).

## Workflows

| Workflow | Runs on | Does |
|---|---|---|
| `ci.yml` (CI) | every pull request; a push to `main` that changes what the build reads; `workflow_dispatch` | builds Debug and Release with `-warnaserror`, so any warning but an advisory for a package (NU1901–NU1904) or for the SDK (NETSDK1238, NETSDK1239) fails the job, and runs the tests on Windows and macOS with a 5-minute timeout and a stop after 20 failures; a push to `main` also keeps both release zips as workflow artifacts for 14 days |
| `release.yml` (Release) | a pushed `v*` tag | checks the tag, builds and tests both zips, publishes an immutable GitHub release |
| `docs.yml` (Docs) | every pull request and push to `main`; `workflow_dispatch` | runs `tools/docs/Test-Docs.ps1`, with the docs gate against the base branch on a pull request ([documentation guide](../00-meta/documentation-guide.md#the-validator)) |
| `links.yml` (Links) | every Monday; `workflow_dispatch` | checks the external links of the Markdown files with lychee, leaving out the review records in `reviews/` |
| `codeql-<language>.yml` | a pull request or a push to `main` that changes the files of its language; every Saturday; `workflow_dispatch` | CodeQL analysis per language (Actions, C# on Windows and macOS, Swift), configured by `.github/codeql/codeql-config.yml`, which leaves out `reviews/` and pins the GitHub Security Lab's C# packs to a version, so the analysis changes only through a commit; Lua and PowerShell have no CodeQL support |

`.github/dependabot.yml` lets Dependabot open one grouped pull request a week for the pinned actions and one for the NuGet packages of `companion/`; it keeps every action pinned to a commit and updates the version comment.
The CodeQL packs and the SDK in `companion/global.json` are raised by hand.
On Dependabot's pull requests `docs.yml` runs `Test-Docs.ps1` without `-Base`: a version bump changes files that documents cover without changing what they describe, so the docs gate would only ask for `last-reviewed` bumps; the document checks still run.

## CI

- The paths the build reads are listed in `ci.yml` twice: under `push.paths`, and in its first step, which skips the rest of a pull request's job when none of them changed.
  The two lists stay in step.
- The `CI on main` ruleset requires the `Windows`, `macOS` and `Docs` checks before a pull request merges into `main`.
- The `Protect main` ruleset blocks force pushes to `main` and its deletion, with no bypass; the `Release tags` ruleset lets only an administrator of the repository create, move or delete a `v*` tag.
- Pull requests always start the CI jobs, because a workflow that a path filter never starts leaves its required checks pending.
- Both jobs call `tools/build-release.ps1`, the same script a developer runs by hand ([build and publish](../20-development/build-and-publish.md)).
- macOS runs on the `xcode-27` preview image, the only one with Xcode 27.2, which the .NET 11 Mac Catalyst SDK requires; a step selects it with `xcode-select`.
  CodeQL's macOS job builds nothing (buildless extraction after a restore), so it runs on the regular `macos-26` image.
- Jobs that build nothing use the `ubuntu-slim` runner, which has PowerShell and the GitHub CLI.
- A full run takes about 6 minutes on Windows and 3 on macOS.
- GitHub's macOS runners sometimes never pick a job up; such a job stays queued and is cancelled after about 15 minutes without a log, which fails its run.
  The scheduled CodeQL runs are on Saturdays for that reason: from 4 November to 23 December 2026, 12 of 69 C# and Swift runs on weekdays got no macOS runner, and none of 28 at weekends.
  A macOS job that has no runner after 3 minutes isn't waited for: a pull request merges once the other checks pass, and a required check stuck that way is re-run instead of bypassed.

## Release

`release.yml` publishes the release for a `v<VersionPrefix>` tag, after these checks:

- the tag matches `VersionPrefix` in `companion/Directory.Build.props`, and the tagged commit is on `main`;
- [CHANGELOG.md](../../CHANGELOG.md) has a section for that version whose heading ends with the date (`YYYY-MM-DD`), which isn't empty and has no relative links, because the release page and mod.io can't resolve them;
- the version isn't released yet.

Then it builds and tests both zips, attests their build provenance, creates the release as a draft, compares the draft's files with the built ones, publishes it and verifies GitHub's attestation (`gh release verify`).
The provenance job (`actions/attest-build-provenance`) runs apart from the build, so only it holds `id-token: write` and `attestations: write`, and the release job waits for it.
Everything goes through the `gh` CLI: GitHub's own release actions are archived, and third-party ones would get write access to the releases.

- Releases are immutable (Settings → General → Releases): once published, a release's tag and files can't change and its tag name can't be used again, so a fix needs a new version.
- A tag whose run failed before publishing can be moved, or its run re-run.
- A download is checked against the release attestation with `gh release verify-asset <tag> <zip>`, and against the build provenance, which names the workflow and the commit that built it, with `gh attestation verify <zip> --repo Zagrthos/TF3-DRPC`.
- The NuGet restore has no lock files: the app's target framework depends on the operating system, so each platform would need its own, and a locked restore could refuse `publish -r` and a rolled-forward SDK; this was not tried.
- The release has `TF3-DRPC-<version>-windows-x64.zip`, `TF3-DRPC-<version>-macos-arm64.zip` and `SHA256SUMS.txt`; each zip holds `LICENSE.txt` and `THIRD-PARTY-NOTICES.txt`, which `tools/new-third-party-notices.ps1` writes from the publish's restore output.
- The mod has no workflow: it is uploaded by hand from the game's Mod Hub, the only place that validates it and prepares it for consoles.
