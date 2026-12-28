---
title: Portable app
type: rules
summary: Where the companion app may write, on Windows and on the Mac, and what it never touches.
audience: [agent, human]
covers: [companion/Tf3Drpc.App/Services/General/PathServiceBase.cs, companion/Tf3Drpc.App/Platforms/*/*PathService.cs]
last_reviewed: 2026-12-27
status: current
---

# Portable app

The companion app is unpacked and started, and these rules keep it from leaving anything behind.
How they are met, and what the system writes by itself, is in [portable operation](../400-reference/companion/045-portable-operation.md).

1. **The app writes only into the folder `DATA` beside its own files, on both systems,** because a user deletes one folder and everything is gone.
   Its settings and its logs go there through `IPathService`.
   On the Mac this replaces the general rule on the [folders of an application](490-interface-rules.md#on-the-mac), because the app has no installer and no uninstaller there either.
2. **On the Mac that folder stands beside the `.app` and never inside it,** because a changed file inside breaks the signature.
3. **The app writes nothing into the registry and into the folders of the user, and uses neither `Preferences` nor `SecureStorage` nor `FileSystem.AppDataDirectory`,** because each of them leaves something behind.
4. **The app does not start with the system,** neither through a `Run` key nor through a login item, because a user starts it when they play.
5. **The readme tells the user to choose a folder that only their account can change,** because whoever can write there can replace the app itself.
   For the same reason the app does not look for links that somebody planted in `DATA`.
