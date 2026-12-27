using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.GameLog;

namespace Tf3Drpc.Core.Structs.GameLog;

/// <summary>
/// The parsed first line of a game log entry.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct GameLogEntry : IEquatable<GameLogEntry>
{
    /// <summary>
    /// The time of the log line.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; }

    internal GameLogLevel Level { get; init; }

    /// <summary>
    /// The text of the log line after its header.
    /// </summary>
    public string Message { get; init; }

    /// <summary>
    /// Whether the message continues on the following lines.
    /// </summary>
    public bool StartsMultiLine { get; init; }

    /// <inheritdoc/>
    public bool Equals(GameLogEntry other)
        => (Timestamp == other.Timestamp) &&
            (Level == other.Level) &&
            string.Equals(Message, other.Message, StringComparison.Ordinal) &&
            (StartsMultiLine == other.StartsMultiLine);

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
        => (obj is GameLogEntry other) && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => HashCode.Combine(Timestamp, Level, Message, StartsMultiLine);

    /// <summary>
    /// Tells whether two values are equal.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    public static bool operator ==(in GameLogEntry left, in GameLogEntry right)
        => left.Equals(right);

    /// <summary>
    /// Tells whether two values differ.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    public static bool operator !=(in GameLogEntry left, in GameLogEntry right)
        => !left.Equals(right);
}
