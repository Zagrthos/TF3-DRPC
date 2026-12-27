using System;
using System.Runtime.InteropServices;

namespace Tf3Drpc.Core.Structs.Game;

/// <summary>
/// A Steam account's data folder of the game and the time its game log was last written, if it has one.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct UserDataCandidate
{
    /// <summary>
    /// The folder of the user data.
    /// </summary>
    public required string Folder { get; init; }

    /// <summary>
    /// The time the log in the folder was last written, or null when it has none.
    /// </summary>
    public DateTimeOffset? LogWritten { get; init; }
}
