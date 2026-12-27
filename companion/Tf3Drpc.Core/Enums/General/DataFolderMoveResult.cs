namespace Tf3Drpc.Core.Enums.General;

/// <summary>
/// What became of the data folder that an earlier version kept beside the app.
/// </summary>
internal enum DataFolderMoveResult
{
    /// <summary>
    /// There was no file of the app to take over.
    /// </summary>
    NothingToDo,

    /// <summary>
    /// Every file of the app is in the new folder and the old ones are deleted.
    /// </summary>
    TakenOver,

    /// <summary>
    /// The new folder holds a file of the same name with other content, so the old files stay.
    /// </summary>
    Kept,

    /// <summary>
    /// A file could not be copied or deleted or is a link, so the old folder keeps what is not proven copied.
    /// </summary>
    Failed
}
