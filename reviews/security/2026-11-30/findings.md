# Security review of 2026-11-30: findings

Reviewed: the whole repository at commit `68a2f21` on `main`.
No finding is High.
One is Medium and was not executed, because it needs Windows; eight are Low and one is informational, each with an executed reproduction.
Production source was not changed.

A second reviewer then read the code on its own, checked every finding against the source and ran the reproductions.
It confirmed S01 to S05, S07 and S08, lowered S06, corrected details in several write-ups and added S09 and S10.
Its corrections are worked into the text below; where the two passes disagreed, the section says so.

Severity follows the security scale (High: directly exploitable for code execution, data theft or bypassed authentication; Medium: needs specific conditions, significant impact; Low: hardening or small impact).
Priority follows the earlier reviews (P2: wrong behaviour a user can run into; P3: hardening).
Confidence says how sure the review is that the finding is real, from 0 to 1; it is the lower of the two reviewers' values.

| ID | Severity | Priority | Confidence | Title | Reproduction | Outcome |
|---|---|---|---|---|---|---|
| S01 | Medium | P2 | 0.7 | On Windows the app talks to whoever owns the pipe `discord-ipc-0` and lets it impersonate the user | not executed (Windows); `windows/pipe-squat-check.ps1` | fixed in [#14](https://github.com/Zagrthos/TF3-DRPC/pull/14); Windows not run |
| S02 | Low | P3 | 0.8 | On macOS the app does not check who owns the socket `discord-ipc-0`, and looks in `/tmp` without the directory variables | executed, `core/SecurityReviewTests.cs` | fixed in [#14](https://github.com/Zagrthos/TF3-DRPC/pull/14) |
| S03 | Low | P3 | 0.8 | Any writer of the game log can set the status, and the save name reaches Discord unfiltered | executed, `core/SecurityReviewTests.cs` | fixed in [#14](https://github.com/Zagrthos/TF3-DRPC/pull/14) |
| S04 | Low | P3 | 0.6 | The game is recognised by its process name alone, also when the process belongs to another account | executed for the Core parts, `core/SecurityReviewTests.cs` | fixed in [#15](https://github.com/Zagrthos/TF3-DRPC/pull/15); not run with the game |
| S05 | Low | P3 | 0.8 | The app log names the user folder and the Steam account, and the bug report asks for that log | executed, `core/SecurityReviewTests.cs` | fixed in [#15](https://github.com/Zagrthos/TF3-DRPC/pull/15) |
| S06 | Informational | P3 | 0.8 | Saving the settings writes through a link planted in the `DATA` folder | executed, `core/SecurityReviewTests.cs` | documented in [#15](https://github.com/Zagrthos/TF3-DRPC/pull/15) |
| S07 | Low | P3 | 0.7 | A release build does not record its inputs and leaves no proof of where it was built | executed, `tooling/supply-chain-check.ps1` | partly fixed in [#16](https://github.com/Zagrthos/TF3-DRPC/pull/16); lock files and signing open |
| S08 | Low | P3 | 0.5 | `main` and the `v*` tags are protected only by required checks | executed, `tooling/main-ruleset.json` | fixed in the repository settings |
| S09 | Low | P3 | 0.7 | Error messages from the Discord endpoint are logged without a limit | executed, `core/SecurityReviewTests.cs` | fixed in [#14](https://github.com/Zagrthos/TF3-DRPC/pull/14) |
| S10 | Low | P3 | 0.6 | A listener on `discord-ipc-0` that never answers keeps the app from the real Discord | executed, `core/SecurityReviewTests.cs` | fixed in [#14](https://github.com/Zagrthos/TF3-DRPC/pull/14) |

The test output quoted below is in [core/results-macos.txt](core/results-macos.txt).

## S01 — Medium, P2: On Windows the app talks to whoever owns the pipe `discord-ipc-0` and lets it impersonate the user

**Where:** `companion/Tf3Drpc.Core/Discord/DiscordConnector.cs:41-48`

**What happens:**
The app connects to `\\.\pipe\discord-ipc-0` to `-9`, in this order, and takes the first pipe that exists.

```csharp
NamedPipeClientStream pipe = new(".", name, PipeDirection.InOut, PipeOptions.Asynchronous);
```

Two things are missing.

1. The app never checks who owns the pipe.
   A process that creates `discord-ipc-0` before Discord does (Discord not running yet, or started later and moved on to `discord-ipc-1`) receives the handshake and every presence update: the save name, the rank, the money, the play time.
2. The four-argument constructor uses `TokenImpersonationLevel.None`.
   .NET then does not set `SECURITY_SQOS_PRESENT`, and Windows falls back to its default, `SecurityImpersonation`.
   The pipe's owner can call `ImpersonateNamedPipeClient` and act with the user's token.
   Windows grants that to a server with `SeImpersonatePrivilege`, which service accounts have (a compromised local service, for example).

The attacker must already run code on the same computer, under another account.
A process of the same account gains nothing: it can already do everything the user can.
So the realistic case is a step from a service account to the logged-in user, and the lesser case is another account reading the presence.
A service account with that privilege usually has other ways up as well, so Medium is the ceiling.

**Evidence:**
Not executed: the review ran on macOS.
[windows/pipe-squat-check.ps1](windows/pipe-squat-check.ps1) is the check to run on Windows; its header says what each way of running it shows.
The same missing peer check is executed for the Unix socket in S02.

The sources the reasoning rests on:

- .NET, `NamedPipeClientStream.cs`: the constructor passes `TokenImpersonationLevel.None`.
  <https://github.com/dotnet/runtime/blob/main/src/libraries/System.IO.Pipes/src/System/IO/Pipes/NamedPipeClientStream.cs>
- .NET, `NamedPipeClientStream.Windows.cs`: `if (_impersonationLevel != TokenImpersonationLevel.None) { _pipeFlags |= ...SECURITY_SQOS_PRESENT; ... }`.
  <https://github.com/dotnet/runtime/blob/main/src/libraries/System.IO.Pipes/src/System/IO/Pipes/NamedPipeClientStream.Windows.cs>
- Microsoft Learn: "By default, a server impersonates at the SecurityImpersonation impersonation level. However, when the client calls the CreateFile function ... the client can use the SECURITY_SQOS_PRESENT flag to control the server's impersonation level."
  <https://learn.microsoft.com/windows/win32/ipc/impersonating-a-named-pipe-client>
- Microsoft Learn, `ImpersonateNamedPipeClient`: impersonation is allowed when the caller has `SeImpersonatePrivilege` or "the authenticated identity is same as the caller".
  <https://learn.microsoft.com/windows/win32/api/namedpipeapi/nf-namedpipeapi-impersonatenamedpipeclient>
- libuv, which Discord's pipe server is built on, creates the first instance with `FILE_FLAG_FIRST_PIPE_INSTANCE` and reports an existing name as "address in use", so the first process to take the name keeps it.
  <https://github.com/libuv/libuv/blob/v1.x/src/win/pipe.c>

Not confirmed from a primary source: that an account in another session can create the name, and how Discord reacts to a taken name.
The hostile owner also has to give its pipe an access list that lets the user connect; the default one lets no other account write.
All three are what the check on Windows shows.

**Fix:**
Pass the options that .NET has for exactly this:

```csharp
NamedPipeClientStream pipe = new(
    ".", name, PipeDirection.InOut,
    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
    TokenImpersonationLevel.Identification,
    HandleInheritability.None);
```

`CurrentUserOnly` makes the client compare the pipe's owner with the current user after connecting and throw `UnauthorizedAccessException` on a mismatch, which `IsConnectFailure` already treats as "try the next pipe".
`Identification` lets Discord see who connected and nothing more.
Both are needed: the owner check runs after the connection exists.
Microsoft Learn says the option "verifies both the user account and elevation level", so test it with Discord elevated and with the app elevated: one of the two may then refuse the other.

## S02 — Low, P3: On macOS the app does not check who owns the socket `discord-ipc-0`, and looks in `/tmp` without the directory variables

**Where:** `companion/Tf3Drpc.Core/Discord/DiscordConnector.cs:67-107`, `companion/Tf3Drpc.Core/Constants/DiscordIpcConstants.cs:27`

**What happens:**
The socket directory is the first of `XDG_RUNTIME_DIR`, `TMPDIR`, `TMP` and `TEMP` that is set, otherwise `/tmp`.
That is the same order Discord uses, so the lookup itself is right.
The app then sends the handshake and the presence without checking that the socket belongs to the current user.

On a normal macOS session `TMPDIR` is a folder only the user can open, so only the user's own processes can sit there, and no attack path exists.
The gap opens only when none of the four variables is set (a start from a stripped environment): `/tmp` is writable by every account, and the first account to create `/tmp/discord-ipc-0` receives the presence.
This is hardening, not an open door.

**Evidence:** executed, `S02_AnyListenerOnTheSocketPath_ReceivesTheHandshakeAndThePresenceAsync` and `S02_WithoutDirectoryVariables_TheSocketIsLookedUpInTmp`.
The first test listens as the same user, so it shows what the endpoint receives, not a crossing between accounts; that no owner check exists is from reading the code.

```text
impostor received handshake: {"v":1,"client_id":"1559680023458484244"}
impostor received activity:  {"cmd":"SET_ACTIVITY","nonce":"<guid>","args":{"pid":<pid>,"activity":{"details":"My private savegame","state":"$15.6M",...}}}
socket directory without the variables: /tmp
mode of that directory: OtherExecute, OtherWrite, OtherRead, GroupExecute, GroupWrite, GroupRead, UserExecute, UserWrite, UserRead, StickyBit
```

**Fix:**
Use `NamedPipeClientStream` on macOS as well.
With an absolute path as the pipe name it connects to that Unix socket, and with `PipeOptions.CurrentUserOnly` it compares the peer's user ID with the own one.
One code path for both platforms then fixes S01 and S02.
Executed, `S02Fix_ThePipeClient_TakesAnAbsoluteSocketPathAndChecksTheUserAsync`: the pipe client connects to a socket of the same user and exchanges bytes.
Keep a check that the socket exists before connecting: a missing socket costs the whole timeout, 300 ms each and 3 s for the ten endpoints while Discord is off.

```text
same user: connected, sent 7, received 42
missing socket: TimeoutException after about 300 ms
```

## S03 — Low, P3: Any writer of the game log can set the status, and the save name reaches Discord unfiltered

**Where:** `companion/Tf3Drpc.Core/GameLog/GameLogEventClassifier.cs:92-102`, `companion/Tf3Drpc.Core/Utilities/RegexUtils.cs:14`, `companion/Tf3Drpc.Core/Utilities/PresenceValueUtils.cs:36`, `companion/Tf3Drpc.Core/Presence/PresenceBuilder.cs:116-120`

**What happens:**
A log line counts as the mod's status when its message starts with `[drpc-status] ` and holds JSON with `"v":1`.
The header's thread and category are matched as "any 16 and any 15 characters", and nothing ties the line to the mod.
Every script mod in the game can call `log.message` and so set every value of the presence.
The same holds for the game's own event texts: a mod can log `Game is ready` or `Normal shutdown. Bye!` and move the state.

Most values are numbers or map to fixed texts.
`saveName` is free text, and it goes into the presence as it is: line breaks, the bell character, zero-width characters and the right-to-left override survive.
It is shown only when the user's own template of the custom preset contains `{saveName}`; no ready-made preset uses it.

The effect: a mod the user installed, which otherwise cannot leave the game's script sandbox, can put up to 128 characters of its choice under the user's name in Discord, for every friend and server to see.
Discord shows them as plain text; an address in it is not a link.

**Evidence:** executed, `S03_AStatusLineFromAnyThreadAndCategory_IsAccepted` and `S03_TheSaveName_ReachesThePresenceWithControlAndFormattingCharacters`.

```text
[2026-11-29 20:15:25Z - WARNING  - xxxxxxxxxxxxxxxx - yyyyyyyyyyyyyyy]  -> details: Free text from another mod
details: <U+202E>gpj.evas<U+202C><U+000A>Join discord.gg/example<U+0007><U+200B>
sent to Discord: {"cmd":"SET_ACTIVITY",...,"activity":{"details":"‮gpj.evas‬\nJoin discord.gg/example\u0007​",...}}
```

How Discord draws these characters was not checked.

**Fix:**
The origin cannot be proven: every mod logs through the same channel.
So treat the status as untrusted text.
Remove the control characters (Unicode category Cc) and the direction controls (U+061C, U+200E, U+200F, U+202A to U+202E, U+2066 to U+2069) from `saveName`, and turn runs of white space into one space.
Do not remove the whole category Cf: it holds the joiner that emoji in a save name need.
Do that where the status is read, so the preview shows the same text.
Say in [the status line](../../../docs/40-reference/mod/status-line.md) and in `SECURITY.md` that any mod can write the line.

## S04 — Low, P3: The game is recognised by its process name alone, also when the process belongs to another account

**Where:** `companion/Tf3Drpc.App/Services/GameProcessService.cs:37-45`, `companion/Tf3Drpc.App/Services/PathServiceBase.cs:76-79`, `companion/Tf3Drpc.App/Services/TranslationService.cs:94`, `companion/Tf3Drpc.Core/GameLog/GameLogReader.cs:28-29`, `companion/Tf3Drpc.Core/State/GameStateMachine.cs:81`

**What happens:**
The first process called `TransportFever3` is the game, whoever owns it and wherever its file is.
Two things follow when another account on the same computer starts a process with that name.

1. Its start time cannot be read, so it is null.
   The start time is the only guard against the previous session's log (decision 0019).
   Without it the app reads the user's own log from the start and shows the last session again, if that session ended without a shutdown line (a crash, a killed process).
   The user's Discord then says they are playing while they are not.
2. On macOS its path can be read.
   The folder of that file becomes the game folder, and `base/strings/<language>/LC_MESSAGES/base.mo` in it supplies the game's texts.
   The rank names, "Loading", "Campaign" and "Paused" then say whatever that file says, with the default preset too.
   A label from that file is also joined into the preset's template before it is rendered (`companion/Tf3Drpc.Core/Presence/PresencePresets.cs:60-64`), so a label that contains `{saveName}` is read as a placeholder.

Both need a second account on the same computer.
A process of the user's own account can do the same, but it could also talk to Discord directly.
Windows was not checked: there the path of another account's process is normally not readable, so only the first point is expected.

**Evidence:** executed, three tests.
`launchd` (process 1, owned by root) stands in for a process of another account.
The second and third test run the Core types with the values the app would pass; the way from the process to the folder in the App project was read, not run.

```text
processes found by the name launchd: 1
process 1: start time not readable (Win32Exception), path /sbin/launchd
start time known:   state Starting, save <none>
start time unknown: state Playing, save YesterdaysSave, year 1925
details with the default preset: Text chosen by the owner of the decoy
state with the default preset:   March 1925 · more of it
```

**Fix:**
Find out who owns the process and ignore one that is not the current user's.
That needs a platform call on each side; .NET has no portable one.
Take the game's texts from a folder that is known to be the game's: a library folder from Steam's own list (`steamapps/libraryfolders.vdf`), not the folder of whichever process has the name.
Two shortcuts do not work: refusing every process without a start time drops a real game whose start time is unreadable for a moment, which `GameProcessService.cs:47-52` allows on purpose, and checking that the folder ends in `steamapps/common/Transport Fever 3` accepts a decoy in any folder named like that.

## S05 — Low, P3: The app log names the user folder and the Steam account, and the bug report asks for that log

**Where:** `companion/Tf3Drpc.Core/Logging/LogMessages.cs:34-35`, `:49-50`, `:74-75`; `companion/Tf3Drpc.App/Logging/LogMessages.cs:14-15`, `:20-21`, `:45-55`; `.github/ISSUE_TEMPLATE/bug_report.yml:73-78`

**What happens:**
The daily log writes the paths as they are.
The data folder and the game's paths hold the name of the user folder, and the log path holds the folder under `userdata`, which is the Steam account ID and leads to the public Steam profile.
The bug report form asks for the lines of this log in a public issue.
It warns twice and has a required privacy tick, so the remaining risk is a reporter who pastes without reading; `SECURITY.md` names exactly these two details as personal data.

**Evidence:** executed, `S05_TheAppLog_CarriesTheUserFolderAndTheSteamAccountAsync`.

```text
Information: The game started. Executable: /Users/<name>/Library/Application Support/Steam/steamapps/common/Transport Fever 3/TransportFever3.
Information: Game paths: log /Users/<name>/Library/Application Support/Steam/userdata/123456789/3493540/local/crash_dump/stdout.txt, profile ..., game folder ....
```

**Fix:**
Shorten the paths before logging: the user folder to `~`, the folder under `userdata` to `<steam-account>`.
The log stays as useful, and a pasted log is clean without the reporter's help.

## S06 — Informational, P3: Saving the settings writes through a link planted in the `DATA` folder

**Where:** `companion/Tf3Drpc.Core/Settings/SettingsStore.cs:53`, `:63-64`; `companion/Tf3Drpc.Core/Constants/SettingsConstants.cs:10`

**What happens:**
Every save writes `settings.json.tmp`, a fixed name, with `File.WriteAllText` and moves it over `settings.json`.
If that name is a symbolic link, the settings text overwrites the link's target, and the link itself becomes `settings.json`.
The daily log file has a predictable name too and is opened for appending by the logging library, so the same holds for it by reading; that part was not executed.
On Windows a normal account cannot create a symbolic link to a file, but it can create a directory junction, so `DATA` or `DATA\logs` as a whole can point elsewhere.

The first pass rated this Low; the second reviewer lowered it, and that is right.
It matters only when another account can write to the app's folder, and an account that can do that can replace the executable itself.
The link adds nothing to what that account already has, and the content written is the settings JSON, not text of its choice.

**Evidence:** executed, `S06_SavingTheSettings_WritesThroughAPlantedLink`.

```text
saved: True
victim file now starts with: {<U+000A>  "language": "game",<U+000A>  "preset": "car
settings.json is a link: True
```

**Fix:**
Say in [the portable app rules](../../../docs/30-conventions/portable-app.md) and in the README that the app's folder must be one only the user can write to.
That is the real boundary; hardening the one file would leave the log file and the folders as they are.

## S07 — Low, P3: A release build does not record its inputs and leaves no proof of where it was built

**Where:** `companion/Directory.Packages.props`, `companion/global.json:5`, `.github/workflows/release.yml` (job `build`), `.github/codeql/codeql-config.yml:7-9`, `tools/build-release.ps1`

**What happens:**
The workflows themselves are careful: every action is pinned to a commit, the only tokens with write rights are `contents: write` in the one job that publishes and `security-events: write` in the three CodeQL jobs, expressions reach scripts only through `env`, and the published release is immutable.
What is left open:

- No `packages.lock.json`.
  The direct packages have exact versions and a version on `nuget.org` cannot change, but nothing records the content hashes or the versions of the packages that come in through others.
- The SDK rolls forward to the newest patch (`rollForward: latestPatch`), and the runtime and compiler packs that end up inside the app follow it.
  Two builds of the same tag at different times can differ.
- The three CodeQL packs have no version, so the analysis that guards `main` runs whatever is newest.
- No Dependabot or Renovate configuration: 24 pinned actions and the package versions move only by hand, so fixes arrive late.
- No build provenance: the release attestation proves the files belong to the release, not that the workflow built them from the tagged commit.
- The zips are unsigned (decision 0024, accepted), and the README shows how to pass SmartScreen and Gatekeeper.
  A player cannot tell the real app from a copy with the same name; the SHA-256 sums sit in the same release as the files.

**Evidence:** executed, [tooling/supply-chain-check.ps1](tooling/supply-chain-check.ps1), output in [tooling/supply-chain-output.txt](tooling/supply-chain-output.txt).

```text
NuGet lock files (packages.lock.json) tracked: 0
Dependabot or Renovate configuration tracked: 0
actions pinned to a commit: 24 of 24 uses lines
build provenance attestation steps in the workflows: 0
signing steps in the workflows or the release script: 0
```

**Fix:**
Give the CodeQL packs a version.
Add `.github/dependabot.yml` for `github-actions` and `nuget`.
Add build provenance for the two zips in a job of its own, with `id-token: write` and `attestations: write`, not in the job that runs the build.
Lock files are worth a try, but not as one switch: the app's target framework depends on the operating system (`companion/Tf3Drpc.App/Tf3Drpc.App.csproj:11-12`), so each platform needs its own lock file, and a locked restore may refuse `publish -r` and a rolled-forward SDK.
None of the lock-file part was tried.
Signing stays the to-do it already is.

## S08 — Low, P3: `main` and the `v*` tags are protected only by required checks

**Where:** the repository's rulesets on GitHub; `.github/workflows/release.yml:13-15`

**What happens:**
The one ruleset, "CI on main", requires the three status checks on the default branch.
A commit still needs those checks to get onto `main`.
What no rule covers: a forced push to `main`, deleting it, a review before a merge, and tags.
Whoever can push can create a `v*` tag, and the release workflow then builds and publishes that commit; its own check asks only that the tagged commit is on `main` at that moment.
With one maintainer this is a question of a stolen token or a slip, not of a second person.

**Evidence:** executed on 2026-11-30, recorded in [tooling/main-ruleset.json](tooling/main-ruleset.json).
The record is trimmed and the token could not see who may bypass the ruleset; the second reviewer could not query GitHub and judged from the record alone.

**Fix:**
Add "block force pushes" and "restrict deletions" to the ruleset for `main`.
Add a tag ruleset for `v*` that restricts creation, update and deletion to the maintainer.

## S09 — Low, P3: Error messages from the Discord endpoint are logged without a limit

**Where:** `companion/Tf3Drpc.Core/Discord/DiscordIpcConnection.cs:267-277`, `companion/Tf3Drpc.Core/Logging/LogMessages.cs:65-66`, `companion/Tf3Drpc.App/MauiProgram.cs:92-96`

**What happens:**
Found by the second reviewer.
Every frame with `"evt":"ERROR"` becomes a warning in the daily log, with its message as it came: up to 64 KiB each, as many as the endpoint sends, line breaks included.
The file logger has no size limit, and a log file stays for 7 days.
Whoever serves the endpoint (the other account of S01 or S02) can fill the disk the portable folder is on and write lines into the app log that look like the app's own.
The real Discord sends such a frame only as the answer to a command.

**Evidence:** executed for the Core part, `S09_ErrorFramesOfThePeer_AreLoggedWithoutALimitAsync`; that the file logger has no limit is from reading its options.

```text
error frames sent: 300, warnings logged: 300, characters logged: 18024600
line break of the peer kept in the log message: True
still connected: True
```

**Fix:**
Cut the message to a few hundred characters, replace control characters, and log at most a few errors per connection.
Set `FileSizeLimitBytes` and `MaxRollingFiles` on the file logger.

## S10 — Low, P3: A listener on `discord-ipc-0` that never answers keeps the app from the real Discord

**Where:** `companion/Tf3Drpc.Core/Discord/DiscordConnector.cs:22-33`, `companion/Tf3Drpc.Core/Discord/DiscordPresenceClient.cs:132-148`

**What happens:**
Found by the second reviewer.
The connector returns the first endpoint that accepts a connection.
When the handshake on it fails, nothing tries the next number: 15 seconds later the app starts at `discord-ipc-0` again and waits 5 seconds for an answer that never comes.
If Discord itself listens on `discord-ipc-1` because the first name was taken, the presence never appears.
It takes another account to take the name on purpose (see S01), but a crashed or half-started client that holds the first name has the same effect.

**Evidence:** executed, `S10_ASilentListenerOnTheFirstEndpoint_KeepsTheAppFromTheSecondAsync`, with a listener that stands in for Discord on `discord-ipc-1`.

```text
attempt 1: connected False, real Discord reached False
attempt 4: connected False, real Discord reached False
```

**Fix:**
After a failed handshake go on with the next endpoint in the same attempt.
`CurrentUserOnly` from S01 closes the hostile case, this closes the accidental one.

## Checked without a finding

The second reviewer checked the rows marked with (2) again and agreed.

| Area | What was checked |
|---|---|
| Secrets and personal data | Every commit of every branch was searched for tokens, keys, passwords, user folders, e-mail addresses and Steam IDs: none. The Discord application ID is public by design. |
| Images | The 10 PNG files hold no text, EXIF or time chunks. |
| Workflows (2) | No `pull_request_target`; pull requests from forks get a read-only token and no secrets; `persist-credentials: false` at all nine checkouts; tag and branch names reach scripts through `env`; the release checks that the tag is on `main` and that the version is new. |
| Published release | `v0.1.0` is immutable; private vulnerability reporting is on. |
| Game log reader (2) | 4 MiB per poll, 1 MiB per line, regular expressions with a time limit, I/O errors caught; a failing tick is logged and the loop goes on. A fuzz run of the follower threw nothing. |
| Forged log lines (2) | A line break in a logged message cannot forge a whole log line: the parser only accepts lines that start with `[`. Whether the game prefixes a mod's continuation lines was not seen in the game. |
| Status JSON (2) | Source-generated deserialisation, no reflection, no polymorphism; numbers out of range read as null; the rank, the year and the month are range-checked before use. 60,000 hostile status lines over all languages and presets threw nothing. |
| Translation files (2) | Sizes and offsets of the `.mo` reader are checked before every slice; 32 MiB limit. 400,000 crafted headers threw nothing. |
| Settings file | 1 MiB limit; every value is checked against a fixed list or cut to 512 characters; a wrong type costs one value. |
| Language code | Read by a regular expression and then looked up in the fixed list of 13 languages, so it cannot steer a path. |
| Templates | A status value is never read as a template again. A label from the game's texts is (see S04). |
| Discord frames (2) | 64 KiB limit, unknown opcodes close the connection, the payload is parsed into four fixed fields. Hostile payloads threw nothing. |
| Links | The two buttons open constant `https` addresses. |
| Single instance | The macOS notification and the Windows redirect only show the settings window. |
| Native calls | `objc_msgSend` with fixed selectors and one `Security.framework` call; no input reaches them. |
| The mod (2) | Reads only, wraps every game call in `pcall`, escapes the JSON completely (bytes 0 to 31, quote, backslash), so a save name cannot break the line. The pattern with a zero byte needs Lua 5.2 or later; which Lua the game runs was not checked here. |
| Tooling scripts | No downloads, no `Invoke-Expression`, no elevation; the test-run scripts drive the user's own game and app. |
