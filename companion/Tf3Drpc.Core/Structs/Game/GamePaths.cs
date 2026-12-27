using System.Runtime.InteropServices;

namespace Tf3Drpc.Core.Structs.Game;

/// <summary>
/// The folders and files of the game that the app reads; a missing part is null.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct GamePaths
{
    /// <summary>
    /// The path of the game log, or null when unknown.
    /// </summary>
    public string? LogPath { get; init; }

    /// <summary>
    /// The path of the profile file, or null when unknown.
    /// </summary>
    public string? ProfilePath { get; init; }

    /// <summary>
    /// The directory of the game, or null when unknown.
    /// </summary>
    public string? GameDirectory { get; init; }

    /// <summary>
    /// Whether the log path, the profile path and the game directory are all known.
    /// </summary>
    public bool IsComplete
        => (LogPath is not null) && (ProfilePath is not null) && (GameDirectory is not null);
}
