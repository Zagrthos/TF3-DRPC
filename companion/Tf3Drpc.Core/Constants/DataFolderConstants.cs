namespace Tf3Drpc.Core.Constants;

/// <summary>
/// The names of what the app writes into its data folder.
/// </summary>
internal static class DataFolderConstants
{
    public const string SettingsFileName = "settings.json";
    public const string LogFolderName = "logs";
    public const string LogFilePrefix = "TF3-DRPC_";
    public const string LogFileDateFormat = "yyyy-MM-dd";
    public const string LogFileExtension = ".log";
    public const string WriteProbePrefix = ".write-test-";

    /// <summary>
    /// The file in which Finder keeps how it shows a folder. The app never writes it.
    /// </summary>
    public const string FinderFileName = ".DS_Store";
}
