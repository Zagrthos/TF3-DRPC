using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Models.GameLog;

namespace Tf3Drpc.Core.Structs.GameLog;

/// <summary>
/// A classified game log event with the time of its log line.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct TimedGameLogEvent : IEquatable<TimedGameLogEvent>
{
    public DateTimeOffset Timestamp { get; init; }

    public required GameLogEvent GameEvent { get; init; }

    public bool Equals(TimedGameLogEvent other)
        => (Timestamp == other.Timestamp) &&
            EqualityComparer<GameLogEvent>.Default.Equals(GameEvent, other.GameEvent);

    public override bool Equals([NotNullWhen(true)] object? obj)
        => (obj is TimedGameLogEvent other) && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(Timestamp, GameEvent);

    public static bool operator ==(in TimedGameLogEvent left, in TimedGameLogEvent right)
        => left.Equals(right);

    public static bool operator !=(in TimedGameLogEvent left, in TimedGameLogEvent right)
        => !left.Equals(right);
}
