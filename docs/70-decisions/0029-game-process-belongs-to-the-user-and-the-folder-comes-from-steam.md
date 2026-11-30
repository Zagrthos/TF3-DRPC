---
title: 0029 The game process belongs to the current user and the game folder comes from Steam's library list
type: decision
audience: [contributor, maintainer, agent]
area: [app, windows, macos]
status: accepted
decided: 2026-11-30
last-reviewed: 2026-11-30
---

# 0029 The game process belongs to the current user and the game folder comes from Steam's library list

## Context

The app took the first process called `TransportFever3` for the game, whoever owned it, and on macOS it used the folder of that process as the game folder.
On a computer with a second account, that account's process of the same name has no readable start time, which removes the guard of [decision 0019](0019-ignore-log-lines-from-before-the-game-started.md), and its folder supplies the game's texts (`base.mo`), whose labels are joined into the preset templates.
The security review of 2026-11-30 found this as S04.

## Decision

The game process must belong to the current user: the app takes the first process of that name that the current user owns, and ignores the others.
A process whose start time or path cannot be read is still accepted when it is the user's.
The game folder comes from Steam's library list (`steamapps/libraryfolders.vdf`) and the game's app manifest, never from the path of the process alone; the running executable only chooses between several installed copies.
A label from the game's texts loses its braces before it joins a template.

## Consequences

- Each platform has a small owner check: the process token against the user on Windows, `proc_pidinfo` against `geteuid()` on macOS.
  Any failure counts as "not owned", so the game of a user whose process cannot be opened is not shown until that works; the to-dos in [status](../10-overview/status.md#before-the-next-release) check both platforms with the game.
- A game in another Steam library is found through the library list, so the old limit of the default library is gone.
- Decision 0019 stays as it is: the owner check is what protects it.
- A decoy folder that is not in Steam's list is never the game folder, whatever it is called.
- `AllowUnsafeBlocks` is on for the Windows target as well, because `[LibraryImport]` needs it.

## Alternatives considered

- Refusing a process without a start time: it drops a real game whose start time is briefly unreadable, which `GameProcessService` allows on purpose.
- Checking that the folder ends in `steamapps/common/Transport Fever 3`: a decoy can be put in a folder with that name.
- The session ID instead of the owner: it is weaker, because it tells which login session a process runs in and not which account owns it.
