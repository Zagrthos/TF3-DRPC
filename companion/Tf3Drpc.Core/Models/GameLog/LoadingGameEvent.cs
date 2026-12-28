namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The game started loading a save game.
/// </summary>
internal sealed record class LoadingGameEvent : GameLogEvent
{
    /// <summary>
    /// The name of the save game.
    /// </summary>
    public required string SaveName { get; init; }
}
