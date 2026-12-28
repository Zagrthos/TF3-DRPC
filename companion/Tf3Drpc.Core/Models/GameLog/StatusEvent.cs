namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The mod wrote a status line.
/// </summary>
internal sealed record class StatusEvent : GameLogEvent
{
    /// <summary>
    /// The status taken from the line.
    /// </summary>
    public required ModStatus Status { get; init; }
}
