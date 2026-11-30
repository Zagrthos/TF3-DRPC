# Security review of 2026-11-30

A security review of the whole repository (the companion app, the mod, the build and release tooling and the GitHub workflows) at commit `68a2f21` on `main`.

The [findings](findings.md) hold ten entries: none High, one Medium (S01, Windows, not executed here), eight Low and one informational, each with an executed reproduction.
Production source was not changed.

The review had two passes.
The first read everything and reproduced S01 to S08.
A second reviewer then read the code without the first pass's findings, checked each finding against the source, ran the tests and wrote some of its own; it confirmed seven findings, lowered S06, corrected details and fixes in several others and found S09 and S10.
The findings hold the corrected text.

## Scope

- `companion/Tf3Drpc.Core` and `companion/Tf3Drpc.App`, every source file: the Discord connection, the game log reader, the status line, the settings, the translation files, the process and path lookup, the platform code.
- `mod/zagrthos_drpc`: the game script and its metadata.
- `.github/workflows`, `.github/codeql`, the issue templates, `tools/build-release.ps1`, `tools/new-third-party-notices.ps1`, `tools/install-mod.ps1`, and a pattern search over `tools/test-run`, `tools/docs` and the scripts under `reviews/`.
- The git history of every branch, for secrets and personal data, and the metadata of the tracked images.
- The repository's settings on GitHub as far as the token could read them: the rulesets, the `v0.1.0` release, private vulnerability reporting.
- Left out: the inside of the NuGet packages and of the .NET runtime, the game itself, Discord itself, and the skill files under `.claude/`.

The working tree moved to the branch `prepare-0.1.1` during the review.
Its one commit after `68a2f21` changes the version number and documents, no reviewed code.

## Run the reproductions

`<repo>` is the repository root and `<scratch>` an empty folder outside it.

1. Export the reviewed code and add the review tests:

   ```sh
   git -C <repo> archive 68a2f21 | tar -x -C <scratch>
   mkdir <scratch>/companion/Tf3Drpc.Core.Tests/Review
   cp <repo>/reviews/security/2026-11-30/core/SecurityReviewTests.cs <scratch>/companion/Tf3Drpc.Core.Tests/Review/
   ```

2. Build and run them, on macOS, from `<scratch>/companion`:

   ```sh
   dotnet build Tf3Drpc.Core.Tests/Tf3Drpc.Core.Tests.csproj
   ./artifacts/bin/Tf3Drpc.Core.Tests/debug/Tf3Drpc.Core.Tests -class "Tf3Drpc.Core.Tests.Review.SecurityReviewTests" -reporter verbose -showLiveOutput -noColor -noLogo
   ```

   All twelve tests pass; a passing test means the reviewed behaviour is present, and its output lines show it (S02 to S06, S09, S10).
   Run them outside a sandbox that hides other processes: one test looks at `launchd`.
   The tests open a socket and files only in the temporary folder and never reach the real Discord.

3. From `<repo>`, `pwsh reviews/security/2026-11-30/tooling/supply-chain-check.ps1` prints what S07 counts.

4. On Windows, `pwsh reviews/security/2026-11-30/windows/pipe-squat-check.ps1` is the check for S01; its header says how to use it.

## Evidence

| File | Content |
|---|---|
| [findings.md](findings.md) | the ten findings with place, effect, evidence and fix, and the list of what was checked without a finding |
| [core/SecurityReviewTests.cs](core/SecurityReviewTests.cs) | twelve tests for `Tf3Drpc.Core.Tests` that reproduce S02 to S06, S09 and S10 and try the fix proposed for S02 |
| [core/results-macos.txt](core/results-macos.txt) | their output on macOS, with the temporary folder, the process ID and the nonce replaced |
| [tooling/supply-chain-check.ps1](tooling/supply-chain-check.ps1) | counts lock files, update configuration, pinned actions, provenance and signing steps (S07) |
| [tooling/supply-chain-output.txt](tooling/supply-chain-output.txt) | its output |
| [tooling/main-ruleset.json](tooling/main-ruleset.json) | the ruleset of `main`, the state of the `v0.1.0` release and what the token could not read (S08) |
| [windows/pipe-squat-check.ps1](windows/pipe-squat-check.ps1) | the check for S01, not executed |

## Limits

- Everything ran on macOS with the .NET SDK 11.0.100. Nothing ran on Windows, so S01 rests on the code, the .NET source and Microsoft's documentation, and the Windows side of S04 and S06 is reasoned, not seen.
- The published app was not started, so that the review could not change a real Discord status. S04, S05 and the App side of S06 are shown through the Core types the app calls, and the App code between them was read, not run.
- Code scanning, Dependabot and secret scanning alerts, the Actions permissions and the secrets list were not readable with the token at hand.
- The second reviewer could run nothing on Windows either, could not query GitHub, and worked in a sandbox that hides other processes, so for it one test of S04 failed and S08 rests on the recorded file.
- Its own eight tests (fuzz runs of the `.mo` reader, the log follower, the status line and the Discord payloads, which threw nothing) are not in this folder; the three that show a finding or a fix were rewritten into `core/SecurityReviewTests.cs`.
- Not checked by either pass: how Discord draws control characters, which Lua version the game runs, and whether the game prefixes the continuation lines of a mod's log message.
- The research for S01 could not confirm from a primary source that an account in another session can create the pipe name, nor how Discord reacts to a taken name.
