# Security policy

This policy tells you how to report a vulnerability in TF3-DRPC privately, and what happens after you do.
Thank you for helping to keep the project and its users safe.

## What this policy covers

- The companion app in [companion/](companion/) and the zips that are released from it.
- The game mod in [mod/](mod/) and its version in the Mod Hub.
- The tools, scripts and workflows of this repository.

A weakness in the game, in Discord or in .NET belongs to its maker, not here.

## Supported versions

Only the newest version receives fixes.

## Reporting a vulnerability

Do not open a public issue, discussion or pull request about a vulnerability, and never post a password, a key or a personal detail anywhere.

1. Open a [private report](https://github.com/Zagrthos/TF3-DRPC/security/advisories/new), which is also behind **Report a vulnerability** in the **Security** tab.
   The report stays private to you and the maintainer until a fix is published.
2. Name the affected version or commit, the steps that reproduce the problem and what an attacker gains.
   Replace your own names and paths with placeholders such as `<userdata>`.

## What happens next

The maintainer confirms the report, works on a fix with you, and agrees with you on a date to publish it.
The fix is published with a GitHub security advisory, which can credit you if you wish.
It says what changes and not how the old behaviour could be attacked.

## How the app treats what it reads

- The app reads the game log, the language setting of the game and its own `settings.json`, and treats all of it as outside input.
- Any mod can write a line into the game log, also one that looks like our [status line](docs/400-reference/mod/015-status-line.md), so the app shortens the name of a savegame to one plain line before Discord sees it.
- The app talks only to a Discord on the same computer whose pipe or socket belongs to the same user ([the connection to Discord](docs/400-reference/companion/095-discord-connection.md#transport)).
- The app accepts the process of the game only when it belongs to the same user, and takes the folder of the game from the library list of Steam and not from the process ([platform](docs/400-reference/companion/025-platform.md)).
- The log of the app shows your home folder as `~` and your Steam account folder as `<steam-account>`.
  Look through it all the same before you share it.
- The repository holds no token and no key.
  The ID of the Discord application is public and no secret.

## Reviews of the security

A review of the security, with its findings and the steps that reproduce them, is never committed and never quoted in a commit or a pull request, because the repository is public.
It stays with the maintainer, so ask before you publish anything of the kind.

## Related

- The rules that the code follows for secrets, logs and outside input are in the [security rules](docs/000-handbook/080-security.md).
- What has to be removed from a log or a picture is in [personal data](docs/000-handbook/035-documentation.md#personal-data).
- The [code of conduct](CODE_OF_CONDUCT.md) covers how people treat each other in this project.
