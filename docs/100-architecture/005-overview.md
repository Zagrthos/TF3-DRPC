---
title: How TF3-DRPC works
type: architecture
summary: How the mod and the companion app work together, why there are two parts, and the sources.
audience: [agent, human]
last_reviewed: 2026-12-27
status: current
---

# How TF3-DRPC works

This page explains the two parts of TF3-DRPC, how they work together and why there are two.

- **[The mod](../400-reference/mod/005-mod.md)** reads the game state (date, mode, company rank, money, network statistics) and writes it as one JSON line to the game log every ~10 s.
- **[The companion app](../400-reference/companion/005-overview.md)**, a portable .NET 11 MAUI app for Windows and macOS published with Native AOT, sits in the tray or menu bar, follows the game log and shows the result in Discord.
  It runs from the extracted zip and writes only into one folder of its own, `DATA` next to it on Windows and a folder in the Library of the user on the Mac.
  It is a MAUI app because one app serves both systems, and a pure WinUI app would be smaller but run only on Windows.

```text
┌──────────────────────── Transport Fever 3 ────────────────────────┐
│  zagrthos_drpc mod (Lua, official API only)                       │
│  game script guiUpdate ── every ~10 s ──► "[drpc-status] {json}"   │
│  game itself ──► main menu, loading, mission lines                │
└───────────────────────────────────────────┬───────────────────────┘
                                            │  game log (stdout.txt in the user data)
                                            ▼
┌──────── Companion app (.NET MAUI, Native AOT; Windows + macOS) ───┐
│  follows the game log + watches the game process                  │
│  ──► Discord IPC (pipe / Unix socket) ──► Discord desktop client  │
└───────────────────────────────────────────────────────────────────┘
```

The mod goes to mod.io through the in-game mod hub; the companion app is released separately, on GitHub.
It can't be one part: the scripting API can't reach another process, mods may contain no executables, and the game's Lua 5.2.2 exports no C API for native extensions.

## Sources

- The TF3 install (Steam on Windows, build 40420 from 2026-10-08, later 40423, 40425 and 40464) with its Teal definitions and base-game scripts.
- The TF3 modding reference (version `2026.12.20.2`, online at <https://tf3-docs.transportfever.net>).
- Test runs in the game on Windows (2026-10-13 to 2026-10-24, and 2026-12-23) and on macOS 27 (2026-10-20 to 2026-10-24).
- The .NET MAUI documentation and the .NET 11 release notes up to GA.

Each document lists its own references.
