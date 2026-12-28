using System;
using System.Runtime.InteropServices;

namespace Tf3Drpc.Core.Structs.Game;

/// <summary>
/// Whether the game process runs and, if known, where its executable is and when it started (UTC).
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct GameProcessInfo
{
    /// <summary>
    /// Whether the game process runs.
    /// </summary>
    public bool IsRunning { get; init; }

    /// <summary>
    /// The path of the running executable, or null when unknown.
    /// </summary>
    public string? ExecutablePath { get; init; }

    /// <summary>
    /// The start time of the process, or null when unknown.
    /// </summary>
    public DateTimeOffset? StartTime { get; init; }
}
