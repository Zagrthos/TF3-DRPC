using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Structs.GameLog;

namespace Tf3Drpc.Core.Models.GameLog;

/// <summary>
/// The relevant events of one poll of the game log and whether the log started over.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct GameLogPollResult : IEquatable<GameLogPollResult>
{
    public IReadOnlyList<TimedGameLogEvent> Events { get; init; }

    public bool Restarted { get; init; }

    public bool Equals(GameLogPollResult other)
        => ReferenceEquals(Events, other.Events) &&
            (Restarted == other.Restarted);

    public override bool Equals([NotNullWhen(true)] object? obj)
        => (obj is GameLogPollResult other) && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(Events, Restarted);

    public static bool operator ==(in GameLogPollResult left, in GameLogPollResult right)
        => left.Equals(right);

    public static bool operator !=(in GameLogPollResult left, in GameLogPollResult right)
        => !left.Equals(right);
}
