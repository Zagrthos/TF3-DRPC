---
title: The companion app
type: reference
summary: What the companion app is, and the outside documentation that its parts rest on.
audience: [agent, human]
last_reviewed: 2026-12-27
status: current
---

# The companion app

This page says what the companion app is and which outside documentation its parts rest on.
The app, named `TF3-DRPC`, is a portable .NET MAUI app for Windows and macOS.
It follows the [game log](../025-game-log.md) and shows the [presence](../presence/005-presets-and-templates.md) in Discord.
The state of the project and its known limits are in [status](../015-status.md).

## References

- .NET 11 MAUI: [What's new](https://learn.microsoft.com/dotnet/maui/whats-new/dotnet-11), [release notes](https://github.com/dotnet/core/tree/main/release-notes/11.0)
- .NET MAUI: [Native AOT on iOS and Mac Catalyst](https://learn.microsoft.com/dotnet/maui/deployment/nativeaot), [Publish an unpackaged Windows app](https://learn.microsoft.com/dotnet/maui/windows/deployment/publish-unpackaged-cli), [Windows App SDK 1.6 (PublishAot for WinUI 3)](https://learn.microsoft.com/windows/apps/windows-app-sdk/release-notes/windows-app-sdk-1-6)
- .NET SDK: [workload sets and `global.json`](https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-sets)
- Tray: [WinUIEx `TrayIcon`](https://dotmorten.github.io/WinUIEx/concepts/TrayIcon.html), [Drastic.Tray](https://www.nuget.org/packages/Drastic.Tray)
- Discord: <https://discord.com/developers/docs>, [Rich Presence overview](https://docs.discord.com/developers/rich-presence/overview)
- Lachee's [discord-rpc-csharp](https://github.com/Lachee/discord-rpc-csharp): reference for the pipe locations, frames and text limits
- Logging: [NReco.Logging.File](https://github.com/nreco/logging)
