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

1. **On Windows the app writes only into the folder `DATA` beside its own files,** because a user deletes one folder and everything is gone.
   Its settings and its logs go there through `IPathService`.
2. **On the Mac it writes only into `~/Library/Application Support/com.zagrthos.tf3drpc/`,** because a program that was only downloaded runs from a place where it cannot write, and a changed file inside the `.app` breaks its signature.
   It asks the system for the folder and never derives it from its own place.
   The one other place that it changes is the `DATA` folder of an earlier version beside the `.app`, which it [takes over and deletes](../400-reference/companion/045-portable-operation.md#the-take-over-of-the-old-folder-on-the-mac).
3. **The app writes nothing into the registry and into any other folder of the user, and uses neither `Preferences` nor `SecureStorage` nor `FileSystem.AppDataDirectory`,** because each of them leaves something behind.
4. **The app does not start with the system,** neither through a `Run` key nor through a login item, because a user starts it when they play.
5. **The readme tells the user to choose a folder that only their account can change,** because whoever can write there can replace the app itself.
   For the same reason the app does not look for links that somebody planted in its data folder.
   The take-over on the Mac is the exception and follows no link, because it deletes files and a link could lead the deletion to the only copy.
