---
title: Your own status text
type: guide
summary: Write the two lines of your Discord status and the tooltip of the image yourself, with placeholders for the values of your game.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Views/Settings/SettingsPage.xaml, companion/Tf3Drpc.Core/Services/Presence/PlaceholderCatalog.cs, companion/Tf3Drpc.Core/Services/Presence/PresenceTemplate.cs]
last_reviewed: 2026-12-30
status: current
---

# Your own status text

Open the [settings](settings.md), choose **Custom** under **Status appearance**, and three text fields appear.
You fill them with your own words and with placeholders, which the app replaces with the values of your game:

```text
{rank} · {balance}
```

In Discord this becomes "Mechanic · $25M".
The preview at the top of the window shows your text while you type, and the app saves it a second after you stop.

## The three fields

| Field | Where it appears |
|---|---|
| **First line** | The upper line of your status |
| **Second line** | The line below it, with " · Paused" added while your game is paused |
| **Image tooltip** | The text that appears when someone hovers over the picture |

At first the fields hold the text of the Career look, so nothing changes until you edit one.
An empty first line shows "Playing".

## Placeholders

The window lists all placeholders with an explanation in your language:

| Placeholder | What it shows |
|---|---|
| `{rank}` | Your company's rank, as in the game bar |
| `{mode}` | "Tycoon", "Sandbox Mode" or "Map Editor", and nothing in a normal game |
| `{date}` | The in-game month and year |
| `{month}`, `{year}` | The in-game month or year alone |
| `{climate}` | The climate of the map |
| `{lines}`, `{stations}` | How many lines and stations you have |
| `{trains}`, `{vehicles}` | How many trains you have, and how many vehicles of all kinds |
| `{passengers}`, `{cargo}` | The passengers and the cargo that you transported so far |
| `{companyValue}` 🔒 | Your company's value |
| `{balance}` 🔒 | Your money |
| `{saveName}` 🔒 | Your savegame's name, or "New Game" before the first save |

> [!WARNING]
> Placeholders marked 🔒 show personal information.
> Everyone who can see your Discord status sees them too.

## Separate the parts

Put a `·` between the parts of a line, and copy it from here if your keyboard doesn't have it.
When a placeholder has no value, the app leaves out its whole part together with the `·`.
So `{rank} · {mode}` shows "Mechanic" in a normal game and "Mechanic · Sandbox Mode" in Sandbox mode.

A part also disappears when a placeholder in it is misspelt.
If something is missing from the preview, compare the spelling with the list in the window.

## More examples

| Your text | What Discord shows |
|---|---|
| `{trains} trains on {lines} lines` | 12 trains on 44 lines |
| `Building since 1850 · {year}` | Building since 1850 · 1905 |
| `{saveName} · {companyValue}` | New Game · $15.6M |
