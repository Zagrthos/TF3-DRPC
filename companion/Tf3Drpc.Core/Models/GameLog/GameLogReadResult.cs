using System.Collections.Generic;

namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The new complete lines of one poll of the game log and whether the log started over.
/// </summary>
internal sealed record class GameLogReadResult
{
    /// <summary>
    /// The lines added since the last read.
    /// </summary>
    public required IReadOnlyList<string> Lines { get; init; }

    /// <summary>
    /// Whether the log started over.
    /// </summary>
    public bool Restarted { get; init; }
}
