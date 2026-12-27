using System;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.GameLog;

namespace Tf3Drpc.Core.Structs.GameLog;

/// <summary>
/// The parsed first line of a game log entry.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct GameLogEntry
{
    /// <summary>
    /// The time of the log line.
    /// </summary>
    public DateTimeOffset Timestamp { get; init; }

    internal GameLogLevel Level { get; init; }

    /// <summary>
    /// The text of the log line after its header.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Whether the message continues on the following lines.
    /// </summary>
    public bool StartsMultiLine { get; init; }
}
