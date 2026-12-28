using Tf3Drpc.Core.Services.Monitor;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Knows where the app's own files and the game's files are.
/// </summary>
internal interface IPathService : IGamePathResolver
{
    /// <summary>
    /// The folder next to the executable that holds everything the app writes.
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
    /// Tells whether the OS started the app from a hidden read-only copy (macOS App Translocation), so the data folder is not next to the real app.
    /// </summary>
    public bool IsTranslocated { get; }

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
