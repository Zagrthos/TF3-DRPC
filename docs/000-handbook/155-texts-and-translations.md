---
title: Texts and translations of this project
type: rules
summary: The languages of the app's own texts, where their files are, and who checks a translation.
audience: [agent, human]
covers: [companion/Tf3Drpc.Core/Resources/Texts.resx]
last_reviewed: 2026-12-27
status: current
---

# Texts and translations of this project

These rules complete the general ones on [localisation](220-localisation.md) for the texts of the companion app.
Which language the app chooses is in [texts and languages](../400-reference/presence/015-texts-and-languages.md).

1. **The app has the 13 languages of the game,** because a player reads the status in the language of the game.
   English is the source in [`companion/Tf3Drpc.Core/Resources/Texts.resx`](../../companion/Tf3Drpc.Core/Resources/Texts.resx), and each of the other 12 has a `Texts.<language>.resx` beside it.
2. **A text that comes from the game is never translated by us,** such as a rank, because the app reads it from the files of the game and shows what the player sees there.
3. **A date and a number in the status follow the language that the app shows and not the region of the user,** because they stand beside texts of that language and look as they do in the game.
   `CultureInfo` supplies the names of the months and the form of the numbers, so they are not in our files either.
   This replaces the rule on dates and numbers of the general page.
4. **A translation is made by machine first and stays that way until a native speaker has checked it.**
   [The status of the project](../400-reference/015-status.md) says which languages are checked, so that nobody takes the others for finished.
