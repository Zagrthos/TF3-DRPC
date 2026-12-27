---
title: Discord connection
type: reference
summary: The Discord application, the transport, the limits of an update and the reconnects.
audience: [agent, human]
covers: [companion/Tf3Drpc.Core/Discord/**, companion/Tf3Drpc.Core/Constants/Discord*.cs, companion/Tf3Drpc.Core/Utilities/Discord*.cs, companion/Tf3Drpc.App/Services/DiscordService.cs]
last_reviewed: 2026-12-27
status: current
---

# Discord connection

How the [companion app](005-overview.md) talks to the Discord desktop client; what it sends is in [presets and templates](../presence/005-presets-and-templates.md).

## Application

- **Application ID:** `1559680023458484244` (not secret).
- **Large image:** Art Asset `cover` ([assets/discord/cover.png](../../../assets/discord/cover.png), a square crop of a harbour in our savegame from the game's photo mode, 1024 × 1024), hover text "Transport Fever 3".
  No small image.

## Transport

- **Endpoint:** Windows named pipe `\\.\pipe\discord-ipc-0` … `-9`; macOS Unix socket `discord-ipc-0` … `-9` in the first folder of `XDG_RUNTIME_DIR`, `TMPDIR`, `TMP` and `TEMP` that is set to an absolute path, otherwise `/tmp`, the order Discord uses.
- **Owner check:** the app connects only to an endpoint that belongs to the current user (`PipeOptions.CurrentUserOnly`), and with `TokenImpersonationLevel.Identification`, so the owner of a pipe can't act with the user's rights.
  A pipe or socket that another account created first is skipped like a missing one.
  On Windows the check compares the elevation too, so the app refuses to start through "Run as administrator" ([platform](025-platform.md#administrator-rights)); a Discord started that way is still skipped, and with UAC off both have full rights and match.
- **Endpoint order:** the app tries `0` to `9` and takes the first endpoint that completes the handshake; one that accepts the connection but fails the handshake, such as a hung client, doesn't hide Discord on a later number.
  A socket file that nothing listens on any more costs the connect timeout of 300 ms.
- **Protocol:** frames of `opcode:uint32 LE, length:uint32 LE, JSON`.
  Handshake (opcode 0, `{"v":1,"client_id":"…"}`), then `SET_ACTIVITY` (opcode 1); answer `PING` with `PONG`; handle `CLOSE`.
- **Client:** our own, in [Tf3Drpc.Core/Discord/](../../../companion/Tf3Drpc.Core/Discord/): `NamedPipeClientStream` on both systems (on macOS with the socket's absolute path, which makes it a Unix socket client), frames serialised through the source-generated JSON context.
  The app has its own client, because third-party libraries such as Lachee's `DiscordRichPresence` depend on Newtonsoft.Json and aren't Native AOT compatible.

## Updates

- **Rate:** Discord allows 5 updates per 20 s; the app sends only on change, at most every ~15 s.
- **Text limits** (as Lachee's library enforces them): `details`, `state` and image texts up to 128 characters, button labels up to 31 UTF-8 bytes, URLs up to 512.
  The app shortens texts before sending.
- **Store button:** `SET_ACTIVITY` carries `"buttons":[{"label":"…","url":"https://store.steampowered.com/app/3493540"}]` only while the [setting](075-settings-file.md) is on; without it the `buttons` key is absent.
  The label is cut to 31 UTF-8 bytes at a character boundary.
  Discord doesn't show the player their own button.
  A refused button comes back as an `ERROR` reply ([rejected presence](#reconnect-and-rejected-presence)); the live test checks that.
- When the game exits, the app clears the presence.

## Reconnect and rejected presence

- **Reconnect:** if Discord isn't running or restarts, the app retries every ~15 s.
- **Write deadline:** a write to Discord that doesn't finish within 5 s drops the connection, so a Discord that stopped reading can't stall the monitor loop; the next update reconnects.
- **Rejected presence:** an `ERROR` reply carrying the nonce of the last `SET_ACTIVITY` means the presence isn't shown.
  The app sends the same content again after 15 s and doubles the wait per further rejection, up to 5 min; changed content is sent at the normal rate.
- **Logged errors:** the app logs the first 5 `ERROR` replies of a connection, each message as one line of at most 256 characters, because the text and the number come from the other end.
