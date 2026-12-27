using Tf3Drpc.Core.Structs.Monitor;

namespace Tf3Drpc.App.Messages.Monitor;

/// <summary>
/// Message sent when the game state, the Discord connection, the resolved language or the presence changed.
/// </summary>
/// <param name="Status">The new status.</param>
internal sealed record class AppStatusChangedMessage(AppStatus Status);
