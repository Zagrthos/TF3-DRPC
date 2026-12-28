using System;

using Microsoft.Extensions.Logging;

using Tf3Drpc.App.Services.General;
using Tf3Drpc.App.Services.Monitor;
using Tf3Drpc.App.Services.Settings;
using Tf3Drpc.App.Services.Translation;

namespace Tf3Drpc.App.Logging.General;

internal static partial class LogMessages
{
    #region Information

    [LoggerMessage(LogLevel.Information, "TF3-DRPC {Version} started. Data folder: {DataDirectory}.")]
    public static partial void AppStarted(this ILogger<CompanionApplication> logger, string version, string dataDirectory);

    [LoggerMessage(LogLevel.Information, "The settings and logs of {OldDirectory} were moved to {DataDirectory}.")]
    public static partial void DataFolderTakenOver(this ILogger<CompanionApplication> logger, string oldDirectory, string dataDirectory);

    [LoggerMessage(LogLevel.Information, "TF3-DRPC is exiting.")]
    public static partial void AppExiting(this ILogger<AppLifecycleService> logger);

    [LoggerMessage(LogLevel.Information, "Game texts for {Language} loaded from {Path}.")]
    public static partial void GameTextsLoaded(this ILogger<TranslationService> logger, string language, string path);

    [LoggerMessage(LogLevel.Information, "Tray icon created: {Created}.")]
    public static partial void TrayCreated(this ILogger<PlatformTrayService> logger, bool created);

    [LoggerMessage(LogLevel.Information, "Language setting changed to {Language}.")]
    public static partial void LanguageSettingChanged(this ILogger<SettingsService> logger, string language);

    [LoggerMessage(LogLevel.Information, "Preset setting changed to {Preset}.")]
    public static partial void PresetSettingChanged(this ILogger<SettingsService> logger, string preset);

    [LoggerMessage(LogLevel.Information, "Theme setting changed to {Theme}.")]
    public static partial void ThemeSettingChanged(this ILogger<SettingsService> logger, string theme);

    [LoggerMessage(LogLevel.Information, "Store button setting changed to {Enabled}.")]
    public static partial void StoreButtonSettingChanged(this ILogger<SettingsService> logger, bool enabled);

    [LoggerMessage(LogLevel.Information, "Template settings changed.")]
    public static partial void TemplatesSettingChanged(this ILogger<SettingsService> logger);

    #endregion Information

    #region Warning

    [LoggerMessage(LogLevel.Warning, "The old data folder {OldDirectory} stays, because {DataDirectory} holds a file of the same name with other content.")]
    public static partial void OldDataFolderKept(this ILogger<CompanionApplication> logger, string oldDirectory, string dataDirectory);

    [LoggerMessage(LogLevel.Warning, "The data folder {OldDirectory} could not be taken over completely to {DataDirectory}, so it stays and the next start tries again.")]
    public static partial void DataFolderNotTakenOver(this ILogger<CompanionApplication> logger, string oldDirectory, string dataDirectory);

    [LoggerMessage(LogLevel.Warning, "The data folder {DataDirectory} is not writable, so settings are not saved and no log file is written.")]
    public static partial void DataNotWritable(this ILogger<CompanionApplication> logger, string dataDirectory);

    [LoggerMessage(LogLevel.Warning, "The log folder {LogDirectory} is not writable, so no log file is written.")]
    public static partial void LogDirectoryNotWritable(this ILogger<CompanionApplication> logger, string logDirectory);

    [LoggerMessage(LogLevel.Warning, "No usable game texts for {Language} (looked in {GameDirectory}), so they are in English.")]
    public static partial void GameTextsNotFound(this ILogger<TranslationService> logger, string language, string? gameDirectory);

    [LoggerMessage(LogLevel.Warning, "The settings could not be saved.")]
    public static partial void SettingsNotSaved(this ILogger<SettingsService> logger);

    #endregion Warning

    #region Error

    [LoggerMessage(LogLevel.Error, "An operation failed, and the app keeps running.")]
    public static partial void OperationFailed(this ILogger<ExceptionReporter> logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "The app could not stop cleanly.")]
    public static partial void ExitFailed(this ILogger<PlatformTrayService> logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "The tray icon could not be created.")]
    public static partial void TrayFailed(this ILogger<PlatformTrayService> logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "The status change could not be sent.")]
    public static partial void StatusSendFailed(this ILogger<MonitorService> logger, Exception exception);

    #endregion Error

    #region Critical

    [LoggerMessage(LogLevel.Critical, "The app ends because of an exception that nobody caught.")]
    public static partial void UnhandledException(this ILogger<ExceptionReporter> logger, Exception exception);

    #endregion Critical
}
