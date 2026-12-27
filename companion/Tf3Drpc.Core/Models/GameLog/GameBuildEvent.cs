namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The log named the game build.
/// </summary>
internal sealed record class GameBuildEvent : GameLogEvent
{
    /// <summary>
    /// The build number.
    /// </summary>
    public required int GameBuild { get; init; }
}
