using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Structs.General;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Knows where the app's own files and the game's files are.
/// </summary>
internal interface IPathService : IGamePathResolver
{
    /// <summary>
    /// The folder that holds everything the app writes: beside the program on Windows, in the Library on the Mac.
    /// </summary>
    public string DataDirectory { get; }

    /// <summary>
    /// The folder of the daily log files.
    /// </summary>
    public string LogDirectory { get; }

    /// <summary>
    /// The path of the settings file.
    /// </summary>
    public string SettingsFilePath { get; }

    /// <summary>
    /// Tells whether the data folder is in the Library of the user (macOS) and not beside the program.
    /// </summary>
    public bool IsDataFolderInLibrary { get; }

    /// <summary>
    /// The take-over of the data folder that an earlier version kept beside the app, or null where no version kept one elsewhere.
    /// </summary>
    public DataFolderMove? DataFolderMove { get; }

    /// <summary>
    /// Tells whether the data folder exists and can be written to.
    /// </summary>
    public bool IsDataWritable { get; }

    /// <summary>
    /// Tells whether the log folder exists (or can be created) and can be written to.
    /// </summary>
    public bool IsLogDirectoryWritable { get; }

    /// <summary>
    /// Tells whether the daily log file is being written. It turns false for good at the first failure.
    /// </summary>
    public bool IsLogFileAvailable { get; }

    /// <summary>
    /// Probes the data folder again and returns whether it can be written to now.
    /// </summary>
    public bool RefreshDataWritable();

    /// <summary>
    /// Records that the daily log file cannot be written. Returns true only for the first report.
    /// </summary>
    public bool ReportLogFileFailure();
}
