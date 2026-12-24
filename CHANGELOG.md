# Changelog

What each release of TF3-DRPC brings. The companion app and the mod are released together. The
app's version is on GitHub, the mod's revision on mod.io.

Each paragraph and list item of a version's section stays on one line: the section is the text
of the GitHub release and the Mod Hub upload, and both show every line break.

## 0.1.1 (app) — 2026-12-24

An update of the companion app. The mod stays at revision 1 and needs no update.

- The app and the mod work with Transport Fever 3's Update 1 (build 40464), checked on Windows. Neither needed a change for it.
- The app runs on the final release of .NET 11 instead of a release candidate.
- The app talks only to a Discord that runs under your own user account, and finds Discord even when an unresponsive program holds its first connection.
- A savegame name is shown as one plain line: line breaks, control characters and characters that turn the text around are left out.
- A day's log takes up no more than about 10 MB.
- The app no longer starts through "Run as administrator": it needs no administrator rights, and started that way it can't reach Discord. It tells you so and closes.
- The app recognises the game only when it runs under your own account, and finds the game's files through Steam's list of library folders, so a game in another library is found as well.
- The app's log shows your home folder as `~` and your Steam account folder as `<steam-account>`.
- `THIRD-PARTY-NOTICES.txt` gives the licence of every package in the app. Some packages were listed without their own licence, or only with a link to it.

**Good to know**

- The app isn't code-signed yet. Windows shows a SmartScreen warning, and macOS blocks the first start. The [README](https://github.com/Zagrthos/TF3-DRPC#3-get-the-companion-app) explains what to do.
- The Windows app needs a processor with the x86-64-v2 instruction sets; the [README](https://github.com/Zagrthos/TF3-DRPC#requirements) lists the requirements.
- The macOS app is experimental and needs a Mac with Apple silicon and macOS 26 or later. This version wasn't tested with the game on macOS; if it shows no status there, please [report it](https://github.com/Zagrthos/TF3-DRPC/issues).

## 0.1.0 (app) and revision 1 (mod) — 2026-10-24

The first release.

**The mod** writes your game's state (date, rank, mode, network and money) to the game's log every 10 seconds. It changes nothing in your game, keeps no data in your savegame, and achievements stay available. Turn it on once per savegame. It is for PC only (Windows and macOS) and needs the companion app. On its own, or on PS5 and Xbox, it has no visible effect.

**The companion app** shows that state in your Discord status:

- Your company's rank and the in-game date, the game mode (Tycoon, Sandbox, map editor), a campaign mission's name, "Paused" and the time played
- Six looks for your status: Career, Network, Era, Alternating, Minimal, or your own text with placeholders, with a live preview and a tooltip on each look
- 13 languages, "Same as the game" by default
- An optional "Get Transport Fever 3" button below your status
- A light, dark or system theme for the settings window, and buttons to this project on GitHub and to the mod on mod.io

It runs from the extracted zip, needs no installation, sits in the Windows tray or the macOS menu bar, and writes only to the `DATA` folder next to itself.

**Good to know**

- The app isn't code-signed yet. Windows shows a SmartScreen warning, and macOS blocks the first start. The [README](https://github.com/Zagrthos/TF3-DRPC#3-get-the-companion-app) explains what to do.
- The macOS app is experimental and needs a Mac with Apple silicon and macOS 26 or later.
- The app runs on .NET 11 RC2, a release candidate with a go-live licence. An update to the final .NET 11 will follow.
