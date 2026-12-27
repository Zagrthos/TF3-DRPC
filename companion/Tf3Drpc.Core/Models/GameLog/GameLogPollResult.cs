using System.Collections.Generic;

using Tf3Drpc.Core.Structs.GameLog;

namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The relevant events of one poll of the game log and whether the log started over.
/// </summary>
internal sealed record class GameLogPollResult
{
    public required IReadOnlyList<TimedGameLogEvent> Events { get; init; }

    public bool Restarted { get; init; }
}
