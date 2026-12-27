using System;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Models.GameLog;

namespace Tf3Drpc.Core.Structs.GameLog;

/// <summary>
/// A classified game log event with the time of its log line.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct TimedGameLogEvent
{
    public DateTimeOffset Timestamp { get; init; }

    public required GameLogEvent GameEvent { get; init; }
}
