# TF3-DRPC: Discord Rich Presence for Transport Fever 3

<img src="assets/discord/cover.png" alt="A harbour in Transport Fever 3" width="128" align="right">

Show what you're doing in **Transport Fever 3** in your Discord status: your company's rank, the in-game date, the game mode, whether the game is paused, and how long you've been playing.
If you like, your network, your money or your savegame's name too.

[Installation](#installation) · [Guides](#guides) · [Troubleshooting](docs/300-guides/troubleshooting.md) · [Report a bug](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=10-bug-report.yml) · [Request a feature](https://github.com/Zagrthos/TF3-DRPC/issues/new?template=20-feature-request.yml)

[![Downloads](https://img.shields.io/github/downloads/zagrthos/tf3-drpc/total)](https://github.com/Zagrthos/TF3-DRPC/releases/latest)
[![Release](https://img.shields.io/github/v/release/zagrthos/tf3-drpc)](https://github.com/Zagrthos/TF3-DRPC/releases/latest)
[![Issues](https://img.shields.io/github/issues/zagrthos/tf3-drpc)](https://github.com/Zagrthos/TF3-DRPC/issues)
[![Pull requests](https://img.shields.io/github/issues-pr/zagrthos/tf3-drpc)](https://github.com/Zagrthos/TF3-DRPC/pulls)
[![Licence](https://img.shields.io/badge/licence-MIT-blue)](LICENSE)

## About

```text
Transport Fever 3
Mechanic
September 1905
01:23:45 elapsed
```

### What Discord shows

| When | Your status |
|---|---|
| The game is starting | "Starting the game" |
| In the main menu | "In the main menu" |
| Loading a game | "Loading..." |
| Playing | your rank and the in-game date, for example "Mechanic" and "September 1905" |
| Paused (pause button or game menu) | the same, with " · Paused" added |
| Tycoon mode, Sandbox mode or the map editor | the mode next to your rank, for example "Junior · Map Editor" |
| A campaign mission | "Campaign" and the mission's name |
| Playing a savegame without the mod | "Playing" |
| The game is closed | nothing; the status disappears |

The timer counts from when you started the game, and starts again when you load a savegame.
Discord accepts a new status at most every 15 seconds, so a change can take that long to show.

### How it works

TF3-DRPC has two parts, and you need both:

- **The mod** runs inside the game and writes the state of your game to the game's log file.
  It changes nothing in your game, and achievements stay available.
- **The companion app** runs next to the game, in the Windows tray or the macOS menu bar.
  It reads the log file and shows your status in Discord.

A Transport Fever 3 mod can't talk to other programs such as Discord, so the mod can't do this alone.

### State

Both parts are published: the app for Windows and the Mac on the [releases page](https://github.com/Zagrthos/TF3-DRPC/releases), and the mod in the game's Mod Hub.
The app for the Mac is [experimental](#first-start-on-a-mac-experimental), and neither app is signed yet.
[Status](docs/400-reference/015-status.md) lists the known limits, and the [changelog](CHANGELOG.md) says what each release brings.

## Get started

### Requirements

- **Transport Fever 3** on Steam.
- The **Discord desktop app**, running and logged in, because the browser version can't receive a status from other programs.
  Discord's activity privacy settings must allow sharing your activity.
- **Windows 10 (version 2004) or later** on a 64-bit processor with the x86-64-v2 instruction sets, or **macOS 26 or later** on a Mac with Apple silicon.

### Installation

#### 1. Get the mod

Subscribe to **Discord Rich Presence** in the game's **Mod Hub** (main menu → "Mod Hub").

#### 2. Turn the mod on for your game

Transport Fever 3 turns mods on per game, so do this once for each savegame:

- **An existing savegame:** in "Load Game", click the gear button next to the savegame, open the **Mods** tab and click **Activate** on "Discord Rich Presence".
  Load the game and **save once** right away, otherwise the mod is only on for this one session.
- **A new game:** open the **Mods** tab in the new game's settings and activate "Discord Rich Presence" before you start.
- **The map editor:** the same, under "Add mods" in the map's gear dialogue.

Campaign missions always start with only their own mods, so there the app shows just the mission's name.

#### 3. Get the companion app

1. Download the zip for your system from the [releases page](https://github.com/Zagrthos/TF3-DRPC/releases): `TF3-DRPC-<version>-windows-x64.zip` or `TF3-DRPC-<version>-macos-arm64.zip`.
2. Extract it to a folder that only your account can change, for example `Documents\TF3-DRPC`, because whoever can write there can replace the app.
   Don't use `Program Files` on Windows, because the app saves its settings next to itself.
3. Start the app as the next part for your system describes.
   It needs no installation.

> [!WARNING]
> The app isn't signed yet, so neither Windows nor macOS can tell you who made it, and both stop its first start.
> Only allow a download from this repository's [releases page](https://github.com/Zagrthos/TF3-DRPC/releases).

#### First start on Windows

Start `TF3-DRPC.exe`.
Windows shows **"Windows protected your PC"** (Microsoft Defender SmartScreen):

1. Click **More info**.
2. Check that the app is `TF3-DRPC.exe`, then click **Run anyway**.

You can also avoid the warning: before you extract the zip, right-click it, choose **Properties**, tick **Unblock** and click **OK**.

#### First start on a Mac (experimental)

The app has had far less use on the Mac than on Windows, so expect rough edges and please [report problems](https://github.com/Zagrthos/TF3-DRPC/issues).
Version 0.1.0 worked in our tests with the game, and version 0.1.1 wasn't tested with the game on a Mac.

macOS blocks the app until you allow it once:

1. Move `TF3-DRPC.app` with Finder to where you want to keep it, for example into your Documents folder.
2. Open the app.
   macOS says that it can't verify it, so click **Done**.
3. Open **System Settings → Privacy & Security**, scroll down to the message about TF3-DRPC and click **Open Anyway**.
   Confirm with your password or Touch ID.
4. Open the app again and confirm **Open**.
   From then on it starts normally.

If you prefer the Terminal, this command does the same as steps 2 and 3:

```bash
xattr -dr com.apple.quarantine ~/Documents/TF3-DRPC.app
```

### First use

Start the app whenever you want to play, before or after the game.
Its icon appears in the **tray** next to the clock on Windows, and in the **menu bar** on a Mac.
Load a game that has the mod turned on, and your rank and the in-game date appear in Discord.

Right-click the icon on Windows, or click it on a Mac, to open its menu.
**Settings…** opens the settings window, where you choose what your status shows, and **Exit** closes the app and clears your status.

### Guides

- [Settings](docs/300-guides/settings.md)
- [Your own status text](docs/300-guides/your-own-status-text.md)
- [Troubleshooting](docs/300-guides/troubleshooting.md)
- [Update and remove](docs/300-guides/update-and-remove.md)
- [Privacy](docs/300-guides/privacy.md)

## Good to know

### Made with AI

Yes, this project was built with AI, namely Claude by Anthropic, working in Claude Code: the mod, the app, the tests and the very text you're reading.
Claude wrote the code and never once got to play the game.
A human decided what to build, tested it in the game and said "no, not like that" a great many times.
That human also knows their way around C# and reviewed the code, so it wasn't waved through unread.
If that bothers you, that's fine; nobody is making you put your rank in your Discord status.
Everyone else: enjoy the trains.

## Contribute

Contributions of every size are welcome, from a corrected translation to a new feature.
[CONTRIBUTING.md](CONTRIBUTING.md) takes you from the first idea to a merged pull request, the [documentation index](docs/README.md) lists every document, and the [code of conduct](CODE_OF_CONDUCT.md) applies to everyone who takes part.
[Releases](docs/500-operations/025-releases.md) says how a new version is published.

## Get help

- Look at [Troubleshooting](docs/300-guides/troubleshooting.md) first, because it solves most problems with an empty status.
- Report a bug or suggest a feature with the [issue forms](https://github.com/Zagrthos/TF3-DRPC/issues/new/choose).
- Report a vulnerability privately, as the [security policy](SECURITY.md) describes.

## Built with

- [.NET MAUI](https://learn.microsoft.com/dotnet/maui/), the framework of the app on both systems.
- [Windows App SDK](https://learn.microsoft.com/windows/apps/windows-app-sdk/), which draws the window on Windows.
- [WinUIEx](https://github.com/dotMorten/WinUIEx), for the tray icon on Windows.
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/), for the settings window.
- [NReco.Logging.File](https://github.com/nreco/logging), which writes the log of the app.

## Licence

Distributed under the MIT Licence.
See [LICENSE](LICENSE) for the full text.
Transport Fever 3 is a trademark of its owners, and this project isn't affiliated with them or with Discord.

## Credits

TF3-DRPC is written and maintained by [Zagrthos](https://github.com/Zagrthos).
[CONTRIBUTORS.md](CONTRIBUTORS.md) lists everyone who contributed and everyone the project thanks.
