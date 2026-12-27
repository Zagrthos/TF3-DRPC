namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The game started loading a mission.
/// </summary>
internal sealed record class MissionLoadingEvent : GameLogEvent
{
    /// <summary>
    /// The number of the mission, or <see langword="null"/> when the line has none.
    /// </summary>
    public int? MissionNumber { get; init; }
}
