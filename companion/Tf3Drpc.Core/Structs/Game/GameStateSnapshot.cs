using System;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Models.GameLog;

namespace Tf3Drpc.Core.Structs.Game;

/// <summary>
/// The game state at one moment; equal snapshots mean nothing changed.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct GameStateSnapshot
{
    /// <summary>
    /// The state of the game.
    /// </summary>
    public GameState State { get; init; }

    /// <summary>
    /// The number of the running mission, or null when there is none.
    /// </summary>
    public int? MissionNumber { get; init; }

    /// <summary>
    /// The time the shown timer counts from, or null for none.
    /// </summary>
    public DateTimeOffset? TimerStart { get; init; }

    /// <summary>
    /// The build number of the running game, once the log named it.
    /// </summary>
    public int? GameBuild { get; init; }

    internal ModStatus? Status { get; init; }

    /// <summary>
    /// Whether the game counts as paused.
    /// </summary>
    public bool IsPaused { get; init; }

    /// <summary>
    /// Tells whether the state is assumed because the game log gave no usable line.
    /// </summary>
    public bool UsesLogFallback { get; init; }
}
