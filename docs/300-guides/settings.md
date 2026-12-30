---
title: Settings
type: guide
summary: Open the settings window and choose the look of your status, the language, the theme and the button to the Steam store.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Views/Settings/SettingsPage.xaml, companion/Tf3Drpc.Core/Services/Presence/PresencePresets.cs, companion/Tf3Drpc.Core/Constants/LanguageConstants.cs, companion/Tf3Drpc.Core/Constants/PresenceConstants.cs]
last_reviewed: 2026-12-30
status: current
---

# Settings

The settings window decides what your Discord status looks like.
There are three ways to open it:

- **On Windows:** double-click the TF3-DRPC icon in the tray, or right-click it and choose **Settings…**.
- **On a Mac:** click the TF3-DRPC icon in the menu bar and choose **Settings…**.
- **On both:** start the app again while it is running.

The top of the window tells you whether the game is running and whether the app is connected to Discord, which it is only while the game runs.
Below that, a **preview** shows your status as it looks right now.
The app saves every change by itself, and Discord shows it within about 15 seconds.

## Status appearance

Choose one of six looks for the two lines of your status:

| Look | First line | Second line |
|---|---|---|
| **Career** (default) | Mechanic | September 1905 |
| **Network** | Lines 44 · Vehicles 118 | Stations 74 · 1905 |
| **Era** | Year 1905 · Tropical | Mechanic |
| **Alternating** | Career, Network and Era in turn | a new one about every 45 seconds |
| **Minimal** | In game · 1905 | |
| **Custom** | your own text | your own text |

Open the list and hover over a look to see it with the values of your own game.
With **Custom** you write the lines yourself, as [Your own status text](your-own-status-text.md) explains.

## Language

The app speaks the language of your game until you choose another one.
Your choice changes both your status and the app, and you find it in two places: in the settings window, and under **Language** in the menu of the icon.

You can choose between Deutsch, English, Español, Français, Italiano, 日本語, 한국어, Nederlands, Polski, Português (Brasil), Русский, 简体中文 and 繁體中文.
**Same as the game** brings you back to the language of the game.

## Theme

The window follows the light or dark mode of your system.
Choose **Light mode** or **Dark mode** if you want it to stay the same, or **Same as the system** to follow the system again.
The theme changes only this window and not your status.

## Steam store button

Turn on **Show a button to the Steam store** to add a "Get Transport Fever 3" button below your status.
Everyone who opens your Discord profile can click it, but Discord doesn't show it to you.
It is off until you turn it on.

## Close the window

You can close the window at any time, because the app keeps running in the tray or the menu bar.
**Exit** at the bottom of the window closes the app itself and clears your Discord status.
The two buttons next to it open this project on **GitHub** and the mod's page on **mod.io** in your browser.
