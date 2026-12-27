---
title: Work on the mod
type: guide
summary: Run the mod from the checkout and see what it writes.
audience: [agent, human]
covers: [tools/install-mod.ps1, mod/zagrthos_drpc/mod.json]
last_reviewed: 2026-12-27
status: current
---

# Work on the mod

How to run the mod from your checkout and see a change in the game.
How the mod works is in [the mod](../400-reference/mod/005-mod.md), the rules for its code in [Lua style](../000-handbook/125-lua.md).

## Before you start

Transport Fever 3 is installed, and `pwsh` is available ([set up a development machine](005-setup.md)).

## Steps

### Link the mod into the staging area

Do this once, with [install-mod.ps1](../../tools/install-mod.ps1):

```sh
pwsh ./tools/install-mod.ps1
```

`-Remove` unlinks it again.
The game then loads the mod straight from your checkout ("My Mods" in the game), so the branch you have checked out is the mod you run.
On Windows the link is a directory junction, on macOS a symbolic link.
After you move the checkout, the link points to the old folder and the game no longer finds the mod: delete the link `zagrthos_drpc` in `<userdata>/staging_area` and run the script again.

### Turn the mod on in a savegame

Turn it on and save once, as the [README](../../README.md#2-turn-the-mod-on-for-your-game) describes.
Without the save, the activation counts for that one load only.

### See a change

Load the savegame again; the game needs no restart.
Then look for `[drpc-status]` lines in the [game log](../400-reference/025-game-log.md).

## Check the result

The game log gets one `[drpc-status]` line about every 10 seconds and no `[drpc]` warning, and the Lua language server reports no problems.
The full test with the app and Discord is in [test by hand](../500-operations/015-manual-test.md).
