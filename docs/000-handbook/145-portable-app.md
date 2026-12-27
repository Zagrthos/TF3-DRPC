---
title: Portable app
type: rules
summary: Where the companion app may write, on Windows and on the Mac, and what it never touches.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Services/PathServiceBase.cs, companion/Tf3Drpc.App/Platforms/*/*PathService.cs]
last_reviewed: 2026-11-30
status: current
---

# Portable app

The companion app writes only into `DATA/` next to its own files.
How that works, and what the operating system writes by itself, is in [portable operation](../400-reference/companion/045-portable-operation.md).

- Settings and logs go to `DATA/` through `IPathService`.
- The app keeps out of the registry and the user profile folders, and uses no MAUI `Preferences`, `SecureStorage` or `FileSystem.AppDataDirectory`.
- The app doesn't start with the system: no `Run` key, no login item.
- `DATA/` stays outside the macOS bundle, because changing files inside it breaks the code signature.
- The app's folder must be one only the user can write to, and the README says so.
  The app doesn't guard its own files against links or junctions planted in `DATA/`, because an account that can write there can also replace the app itself.
