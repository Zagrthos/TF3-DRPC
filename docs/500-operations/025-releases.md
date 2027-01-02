---
title: Releases
type: runbook
summary: The version scheme, and how a release of the app and the mod is prepared, published and checked, and how a failed run is repeated.
audience: [agent, human]
covers: [.github/workflows/release.yml, Directory.Build.props, tools/build-release.ps1, tools/New-ReleaseText.ps1, CHANGELOG.md]
last_reviewed: 2026-12-27
status: current
---

# Releases

Use this runbook to release the companion app and to upload the mod.
Follow it from the top and skip no check.
The rules behind it are in the [working rules](../000-handbook/010-working-rules.md#releases).

**Last run:** 2026-12-24 for version 0.1.1 of the app, with the steps as they were then ([record](../700-records/015-release-0-1-1.md)).

## The version scheme

| Fact | Here |
|---|---|
| Scheme of the app | [Semantic versioning](https://semver.org) |
| Home of its version | `VersionPrefix` in [Directory.Build.props](../../Directory.Build.props) |
| Version of the mod | A revision that counts up, `revision` in [mod.json](../../mod/zagrthos_drpc/mod.json) |
| Tag | `v<version>`, for the app only |
| Released from | `main` |
| Dry run | No, because each push to `main` that changes the app builds and tests both zips with the same script, and [CI](005-ci.md#workflows) keeps them for 14 days |
| Pre-releases | None |
| Published | The app as a release on GitHub, and the mod on mod.io through the Mod Hub of the game |
| Third-party notices | `THIRD-PARTY-NOTICES.txt` in each zip, which [build-release.ps1](../../tools/build-release.ps1) writes through [New-ThirdPartyNotice.ps1](070-third-party-notices.md) |

A release holds three files:

- `TF3-DRPC-<version>-windows-x64.zip`
- `TF3-DRPC-<version>-macos-arm64.zip`
- `SHA256SUMS.txt`

Releases are immutable: once one is published, nobody can change its tag or its files, and its tag name cannot be used again.

## Before you start

- The owner has decided this release ([reviews and merges](../000-handbook/010-working-rules.md#reviews-and-merges)).
- You may create a tag `v*` and upload the mod, which only the maintainer can.
- `main` holds everything that the release should bring, and its last run of `ci.yml` passed.

## Steps

1. In a pull request, raise `VersionPrefix`, and move the entries under `## [Unreleased]` of [CHANGELOG.md](../../CHANGELOG.md) into a new section `## [<version>] - <YYYY-MM-DD>`, with its link at the end of the file.
   Raise `revision` of the mod only when the mod changed.
   Links in the section are complete addresses, because neither the release page nor mod.io can follow a relative one.

   ```sh
   pwsh ./tools/New-ReleaseText.ps1 -Version <version>
   ```

   **Expect:** the text of the release, with each paragraph and list item on one line, and the pull request is merged.
   **Otherwise:** the script names what is missing in the section, so correct it in the same pull request.

2. Take both zips from the run of `ci.yml` on `main`, and test them by hand on [Windows](015-manual-test.md) and on [a Mac with the game](045-manual-test-macos.md).
   Look into `THIRD-PARTY-NOTICES.txt` of each as well.
   The release builds its own zips from the tagged commit, so [the published ones are started once more](#afterwards).

   ```sh
   gh run list --workflow ci.yml --branch main --event push --limit 1
   gh run download <run id> --dir <empty folder>
   ```

   **Expect:** every step passes, and what could not be checked is written down for the record.
   **Otherwise:** correct the cause in a pull request and begin this step again with the zips of its merge.

3. Tag the merged commit on `main` and push the tag:

   ```sh
   git fetch origin
   git tag -a v<version> -m "TF3-DRPC <version>" origin/main
   git push origin v<version>
   ```

   **Expect:** the workflow *Release* starts.
   **Otherwise:** when the push is refused, your account may not create the tag.

4. Follow the run:

   ```sh
   gh run watch <run id>
   ```

   It checks that the tag matches `VersionPrefix`, that the commit is on `main`, that the section of the changelog is complete and that the version is not released yet.
   Then it builds and tests both zips, attests where they were built, creates the release as a draft, compares the files of the draft with the built ones, publishes it and verifies the attestation of GitHub.

   **Expect:** every job passes, and the release holds the three files.
   **Otherwise:** continue with [a failed release](#a-failed-release).

5. Upload the mod in the Mod Hub of the game, when its revision changed or its page needs the new text.
   No workflow does this, because only the Mod Hub validates the mod and prepares it for consoles.
   Write the text into a file outside the repository and paste it there:

   ```sh
   pwsh ./tools/New-ReleaseText.ps1 -Version <version> -OutFile <file>
   ```

   **Expect:** the Mod Hub accepts the upload, and the page on mod.io shows the new revision.
   **Otherwise:** the Mod Hub names what it refuses, so correct that in a pull request first.

## A failed release

Never delete or move the tag, whatever the state is.

| What happened | What to do |
|---|---|
| The run failed after the tag, and the cause was outside the repository, such as no runner for the Mac | Repeat it with `gh run rerun <run id> --failed`, within 30 days. A draft that is left is replaced |
| The run failed after the tag, and the files or the workflow are wrong | Correct the cause and take the next version |
| The run failed after the tag, because a package has a new known vulnerability | Raise the package and take the next version. Repeating the run cannot help |
| The release is published, but the check of its attestation failed | Run `gh release verify v<version>` later. When the release is not immutable, tell the maintainer, because a setting of the repository is off, and take the next version |

## Afterwards

1. Download the published files, check them and start the app once:

   ```sh
   gh release download v<version> --repo Zagrthos/TF3-DRPC --dir <empty folder>
   gh release verify-asset v<version> <zip> --repo Zagrthos/TF3-DRPC
   gh attestation verify <zip> --repo Zagrthos/TF3-DRPC
   ```

   **Expect:** both attestations are valid, and the settings window shows the new version.
   The first one proves that the file belongs to the release, and the second one which workflow built it from which commit.
   **Otherwise:** the release is wrong, so correct the cause and take the next version.

2. Write [a record](../700-records/015-release-0-1-1.md) of what was checked and what was not, and update the [status](../400-reference/015-status.md).

   **Expect:** the state and the known limits name the new version.
   **Otherwise:** none, because the pages are a record only.

3. Update the **Last run** line of this runbook.

   **Expect:** it names the date and the version.
   **Otherwise:** none, because the line is a record only.

## Why it is done this way

- **The `gh` CLI publishes the release,** because the release actions of GitHub are archived, and one of somebody else would get write access to the releases.
- **The attestation has a job of its own,** so the jobs that run the build never hold the permission to sign.
- **The restore has no lock files,** because a locked restore refuses every other patch of the SDK, which [global.json](../../global.json) allows (tried on 2027-01-02).
  The SDK adds the compiler for Native AOT and the trimmer as packages of its own version, so the lock file no longer fits (`NU1004`).
  It would also need a file for each system, the runtime identifier in every project and the same packages in Debug and in Release.
