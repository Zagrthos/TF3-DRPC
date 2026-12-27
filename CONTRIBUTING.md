# Contributing to TF3-DRPC

Thanks for helping.
What the project does for players is in the [README](README.md); everything about working on it is in [docs/](docs/README.md).

## Ways to help

- **Report a bug:** open an issue with your operating system, what you did, what you expected and what happened.
  Attach the app's log from `DATA/logs/` next to the app, and the lines from the game log that matter ([where the game log is](docs/400-reference/025-game-log.md)).
  Remove anything personal from them first.
- **Check a translation:** the app's own texts in the 12 languages other than English were machine-translated and need a check by native speakers.
  They are in `companion/Tf3Drpc.Core/Resources/Texts.<language>.resx`, and the translation issue form says what to send.
- **Suggest a feature:** open an issue and describe what you'd like to see in your status.
- **Change code or docs:** for anything larger than a small fix, open an issue first, so we can agree on the approach.
- **Report a vulnerability** privately, as [SECURITY.md](SECURITY.md) describes.

Issues use forms for bug reports, feature requests and translations; pull requests start from a template with the validation checklist.

## Getting started

1. [Set up your machine](docs/200-development/005-setup.md), and on a Mac also [the Mac steps](docs/200-development/015-setup-macos.md).
2. [Build and publish](docs/200-development/025-build-and-publish.md) the companion app, or [work on the mod](docs/200-development/035-mod-development.md).
3. Follow the rules for the part you change: [C#](docs/000-handbook/115-csharp.md), [Native AOT](docs/000-handbook/135-native-aot.md), [architecture patterns](docs/000-handbook/105-architecture-patterns.md), [Lua](docs/000-handbook/125-lua.md), [written content](docs/000-handbook/155-texts-and-translations.md).
4. Test as the [testing strategy](docs/200-development/045-test-strategy.md) says, and with the game and Discord as in [test by hand](docs/500-operations/015-manual-test.md).
5. Update the documentation with the [docs gate](docs/000-handbook/035-documentation.md#docs-gate).
6. Commit and open a pull request as in [commits and pull requests](docs/000-handbook/045-git-workflow.md).

A change to the app builds in Debug and Release, passes the tests and the analysers, and publishes without a new warning.
Say in your pull request what you tested with the game, and what you couldn't, for example the other platform.

## Keep personal data out

Everything in this repository is public: logs, screenshots and evidence follow [SECURITY.md](SECURITY.md#keeping-personal-data-out).

## Licence

By contributing, you agree that your contributions are released under the project's [MIT Licence](LICENSE).
