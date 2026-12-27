# Security

## Reporting a vulnerability

Report a vulnerability privately through the repository's [Security tab](https://github.com/Zagrthos/TF3-DRPC/security/advisories/new) ("Report a vulnerability"), not in a public issue.
Describe what you found, how to reproduce it, and which app version or commit it affects.

## How the project handles input

- The app treats paths, log content and file input as untrusted: it reads the game log, the game's language setting and its own `settings.json`, and talks only to the Discord app on the same computer.
- Any mod in the game can write lines into the game log, including the mod's [status line](docs/400-reference/mod/015-status-line.md), so the app treats its free text as untrusted and reduces the save name to one plain line before Discord sees it.
- The app talks only to a Discord pipe or socket that belongs to the current user ([Discord connection](docs/400-reference/companion/095-discord-connection.md#transport)).
- The app's log shortens the paths it writes: the user's home folder becomes `~` and the Steam account folder under `userdata` becomes `<steam-account>`, so a log pasted into an issue carries neither; check it before you share it all the same.
- The app accepts the game's process only when it belongs to the current user, and takes the game's folder from Steam's library list, not from the process.
- The repository holds no tokens or credentials; the Discord application ID is public and not a secret.
- Build output, `DATA/` folders, logs and machine-specific settings stay out of commits.

## Security reviews

Security reviews and their evidence (findings, reproductions, attack scenarios) are not committed and not quoted in commit messages or pull requests, because the repository is public.
They stay private with the maintainer; a fix says what it changes, not how the old behaviour could be attacked.

## Keeping personal data out

Everything in this repository is public.
Before you commit logs, screenshots or other evidence:

- Replace local paths with placeholders such as `<repo>`, `<Steam>`, `<userdata>` and `<steam-account>`.
- Leave out user and computer names, account IDs, e-mail addresses, hardware, display size and scaling, time zones and installed software.
- Record UI coordinates in device-independent pixels, and strip the metadata from images.
- Check the presence text in the app's settings window; screenshots of the Discord window stay out, because it shows content unrelated to the test.

`tools/docs/Test-Docs.ps1` checks Markdown for user folders, e-mail addresses and Steam account IDs.
