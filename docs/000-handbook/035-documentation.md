---
title: Documentation of this project
type: rules
summary: What this project adds to the documentation standard, namely its placeholders, what a screenshot may show, its images, the readme and guides for players, the release text and its own check.
audience: [agent, human]
covers: [scripts/Test-ProjectText.ps1, tools/New-ReleaseText.ps1]
last_reviewed: 2026-12-27
status: current
---

# Documentation of this project

These rules complete the [documentation standard](030-documentation.md) for a public repository about a game that runs on people's own computers.

## Personal data

1. **A local path has a placeholder in its place:** `<repo>`, `<steam>`, `<userdata>` or `<steam-account>`, because a real one names a person or an account.
2. **No text, log or picture shows the name of a user or a computer, an account ID, the hardware, the size or scaling of a display, a time zone or the installed software,** because together they lead to a person, and none of it helps a reader.
3. **A picture is stripped of its metadata before it is committed,** because it can hold the place, the device and the date.
4. **No picture shows the window of Discord,** because it holds names and messages of other people.
   Check the text of the status in the settings window of the app instead.
5. **A position on the screen is given in device-independent pixels,** because it then holds for every scaling and says nothing about the display.

## Images

**Every published image is our own:** a picture of our own savegame from the photo mode of the game, also with our own text and shapes on it.
Artwork of others can have terms that are not clear, and nobody can take a published image back.

## Texts for players

1. **The readme is the start page of a player and holds only the installation, the first use and links,** because a player reads it once and looks the rest up later.
   The heading *Requirements* and the third step of the installation keep their words, because the published releases link them.
2. **A guide in [`docs/300-guides/`](../300-guides) is for a player who reads it on GitHub, so it has 150 to 500 words and none of the fixed parts of a guide,** because around a short page they are longer than its content.
   It starts with what the player does, shows every way that the app offers, and leaves out how the app works inside.
3. **A guide names the version when a published one still behaves differently,** because a player reads the guides of `main` and uses a release.
4. **The section of a version in [CHANGELOG.md](../../CHANGELOG.md) has no relative link,** because it is also the text of the GitHub release and of the Mod Hub, which cannot resolve one.
5. **The text for the Mod Hub comes from the script and is never joined by hand,** because the Mod Hub and a GitHub release show every line break, and the file has one sentence per line:

   ```bash
   pwsh tools/New-ReleaseText.ps1 -Version <version>
   ```

## Wording

1. **Write "for example" and "that is" and no Latin abbreviation,** because many readers mix the two up.
2. **Code, paths, commands, keys and lines of a log stand in backticks,** because they are copied letter by letter and a translation leaves them alone.

## Structure

1. **A term that several documents use is explained in the [glossary](../400-reference/005-glossary.md),** and the other documents link it.
2. **A record of a test run, a release or a review goes to [`docs/700-records/`](../700-records),** with the type `history` and from the [template](../900-templates/record.md), because it says what was true on its date and is not corrected later.
   What still holds goes to the page that owns the subject.
3. **A review of the code goes to `reviews/<area>/<date>/`** with its scripts and its evidence, from the [review template](../900-templates/review.md) and its [list of findings](../900-templates/review-findings.md), and gets a row in the [index of the reviews](../../reviews/README.md).
   It can be deleted once its fixes are merged, because Git keeps it.
   A review of the security stays private ([security policy](../../SECURITY.md)).
4. **A page has one `#` heading, and its headings go down one level at a time,** because a screen reader and the outline on GitHub follow the levels.

## The check of this project

`pwsh scripts/Test-ProjectText.ps1` finds personal data in every text file, words that announce a plan outside a plan, and headings that skip a level, because the general checks do not look for them.
The hook before a commit and the job `Docs` on GitHub run it.
