---
title: The companion app
type: index
summary: What the companion app is, and the outside documentation that its parts rest on.
audience: [agent, human]
last_reviewed: 2026-11-30
status: current
---

# The companion app

A portable .NET MAUI app for Windows and macOS that follows the [game log](../025-game-log.md) and shows the [presence](../presence/005-presets-and-templates.md) in Discord.
Name: `TF3-DRPC`.
Decisions are in [70-decisions/](../../70-decisions/README.md), open work in [status.md](../015-status.md).

## Documents

- [platform.md](025-platform.md): the targets, the release zip, icons, the macOS project settings and the MAUI features in use.
- [settings-window.md](065-settings-window.md): the settings window, its placement, layout, theme, pickers, accessibility and macOS look.
- [single-instance.md](055-single-instance.md): how a second start hands over to the running app.
- [portable.md](045-portable-operation.md): the `DATA` folder, what the app never writes, translocation and the logs.
- [projects-and-build.md](035-projects-and-build.md): the projects, the folders, the build setup and the publish size.
- [architecture.md](015-architecture.md): the builder, the services, the messages and the source generators.
- [discord-connection.md](095-discord-connection.md): the application, the transport, the update limits and the reconnects.
- [states.md](085-states.md): the game states and what Discord shows in each.
- [settings-file.md](075-settings-file.md): `DATA/settings.json`.

## References

- .NET 11 MAUI: [What's new](https://learn.microsoft.com/dotnet/maui/whats-new/dotnet-11), [release notes](https://github.com/dotnet/core/tree/main/release-notes/11.0)
- .NET MAUI: [Native AOT on iOS and Mac Catalyst](https://learn.microsoft.com/dotnet/maui/deployment/nativeaot), [Publish an unpackaged Windows app](https://learn.microsoft.com/dotnet/maui/windows/deployment/publish-unpackaged-cli), [Windows App SDK 1.6 (PublishAot for WinUI 3)](https://learn.microsoft.com/windows/apps/windows-app-sdk/release-notes/windows-app-sdk-1-6)
- .NET SDK: [workload sets and `global.json`](https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-sets)
- Tray: [WinUIEx `TrayIcon`](https://dotmorten.github.io/WinUIEx/concepts/TrayIcon.html), [Drastic.Tray](https://www.nuget.org/packages/Drastic.Tray)
- Discord: <https://discord.com/developers/docs>, [Rich Presence overview](https://docs.discord.com/developers/rich-presence/overview)
- Lachee's [discord-rpc-csharp](https://github.com/Lachee/discord-rpc-csharp): reference for the pipe locations, frames and text limits
- Logging: [NReco.Logging.File](https://github.com/nreco/logging)
