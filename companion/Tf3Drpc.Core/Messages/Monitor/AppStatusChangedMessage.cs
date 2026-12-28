using Tf3Drpc.Core.Structs.Monitor;

namespace Tf3Drpc.Core.Messages.Monitor;

/// <summary>
/// Message sent when the game state, the Discord connection, the resolved language or the presence changed.
/// </summary>
internal sealed record class AppStatusChangedMessage
{
    /// <summary>
    /// The new status.
    /// </summary>
    public required AppStatus Status { get; init; }
}
