using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;

using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;
using Microsoft.Maui.LifecycleEvents;

using NReco.Logging.File;

using SharedCode.Logging;

using Tf3Drpc.App.Constants;
using Tf3Drpc.App.Extensions.General;
using Tf3Drpc.App.Services.General;
using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Messages.General;

#if WINDOWS
using Tf3Drpc.App.Platforms.Windows;
#elif MACCATALYST
using Tf3Drpc.App.Platforms.MacCatalyst;
#endif

namespace Tf3Drpc.App;

/// <summary>
/// Builds the MAUI app.
/// </summary>
internal static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        PlatformPathService pathService = new();
        PlatformSingleInstanceService singleInstanceService = new();
        PlatformWindowService windowService = new();
        PlatformContrastService contrastService = new();
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<CompanionApplication>();

        // A service that is missing or that a singleton captured fails the start and not one path later.
        ServiceProviderOptions containerChecks = new()
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        };
        builder.ConfigureContainer(new DefaultServiceProviderFactory(containerChecks));
#if WINDOWS
        builder.ConfigureMauiHandlers(static handlers => handlers.AddHandler<Microsoft.Maui.Controls.Picker, WindowsPickerHandler>());
#elif MACCATALYST
        builder.ConfigureMauiHandlers(static handlers =>
        {
            handlers.AddHandler<Microsoft.Maui.Controls.Picker, MacPickerHandler>();
            handlers.AddHandler<Microsoft.Maui.Controls.Switch, MacSwitchHandler>();
        });
#endif
        builder.ConfigureLifecycleEvents(events =>
        {
#if WINDOWS
            events.AddWindows(windows => windows
                .OnAppInstanceActivated(singleInstanceService.HandleActivation)
                .OnWindowCreated(window =>
                {
                    windowService.Attach(window);
                    contrastService.Attach(window);
                }));
#elif MACCATALYST
            events.AddiOS(ios => ios.SceneOnActivated(_ =>
            {
                windowService.Attach();
                singleInstanceService.Attach();
            }));
#endif
        });

        ConfigureLogging(builder.Logging, pathService);
        builder.Services.AddAppServices(pathService, singleInstanceService, windowService, contrastService);
        builder.Services.AddAppViewModels();

        return builder.Build();
    }

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The service provider owns the file logger provider (2026-10-24).")]
    private static void ConfigureLogging(ILoggingBuilder logging, PlatformPathService pathService)
    {
#if DEBUG
        logging.SetMinimumLevel(LogLevel.Debug);
        logging.AddDebug();
#else
        logging.SetMinimumLevel(LogLevel.Information);
#endif

        // MAUI looks for a file of each font and logs an error when there is none. The app names only a font of Windows, which has no file here.
        logging.AddFilter("Microsoft.Maui.FontManager", LogLevel.None);

        // The path service already counts an unwritable log folder as an unavailable log file.
        if (!pathService.IsLogDirectoryWritable)
            return;

        DailyLogFileUtils.DeleteOldFiles(pathService.LogDirectory, DataFolderConstants.LogFilePrefix, AppConstants.LogRetentionDays, TimeProvider.System);

        // The provider is created here, not lazily by the container, so that a failure cannot escape the start of the app.
        try
        {
            FileLoggerOptions options = new()
            {
                // Only the name is formatted, because a folder with braces in its name is not a valid format.
                FormatLogFileName = _ => GetCurrentLogFile(pathService.LogDirectory),

                // A day's log rolls over between two files of 5 MiB, so nothing written to the log can fill the disk.
                FileSizeLimitBytes = AppConstants.LogFileSizeLimitBytes,
                MaxRollingFiles = AppConstants.LogFilesPerDay,
                HandleFileError = _ => ReportLogFileFailure(pathService)
            };
            FileLoggerProvider provider = new(GetCurrentLogFile(pathService.LogDirectory), options);
            logging.Services.AddSingleton<ILoggerProvider>(_ => provider);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        {
            // The app runs without a log file. The settings window shows the storage problem.
            ReportLogFileFailure(pathService);
        }
    }

    private static string GetCurrentLogFile(string logDirectory)
        => Path.Join(logDirectory, DailyLogFileUtils.GetFileName(DataFolderConstants.LogFilePrefix, TimeProvider.System));

    /// <summary>
    /// Runs on the logger's thread and for every failed write. Only the first report reaches the window.
    /// </summary>
    private static void ReportLogFileFailure(PlatformPathService pathService)
    {
        if (pathService.ReportLogFileFailure())
            WeakReferenceMessenger.Default.Send(new LogFileUnavailableMessage());
    }
}
