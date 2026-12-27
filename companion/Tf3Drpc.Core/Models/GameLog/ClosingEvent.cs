namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The game is shutting down.
/// </summary>
internal sealed record class ClosingEvent : GameLogEvent
{
    /// <summary>
    /// Whether the game exited ungracefully.
    /// </summary>
    public required bool IsCrash { get; init; }
}
