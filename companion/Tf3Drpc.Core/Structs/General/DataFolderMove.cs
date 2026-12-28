using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.General;

namespace Tf3Drpc.Core.Structs.General;

/// <summary>
/// The take-over of an old data folder: where from, where to and how it ended.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct DataFolderMove
{
    /// <summary>
    /// The folder that the files came from.
    /// </summary>
    public required string OldDirectory { get; init; }

    /// <summary>
    /// The data folder of the app.
    /// </summary>
    public required string NewDirectory { get; init; }

    /// <summary>
    /// How the take-over ended.
    /// </summary>
    public required DataFolderMoveResult Result { get; init; }
}
