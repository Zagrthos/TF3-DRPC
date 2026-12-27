using System;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

using Tf3Drpc.App.Logging.General;
using Tf3Drpc.App.Services.General;
using Tf3Drpc.App.Services.Settings;
using Tf3Drpc.App.Views.Settings;
using Tf3Drpc.Core.Enums.General;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Structs.General;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.App;

/// <summary>
/// The MAUI application: one hidden settings window, the tray icon and the monitor loop.
/// </summary>
#pragma warning disable CA1812 // MAUI creates it (2026-10-24)
internal sealed partial class CompanionApplication : Application
#pragma warning restore CA1812
{
    private readonly IServiceProvider _services;
    private readonly IPathService _paths;
    private readonly ITrayService _tray;
    private readonly IMonitorService _monitor;
    private readonly IWindowService _windows;
    private readonly IMainThreadService _mainThread;
    private readonly ILogger<CompanionApplication> _logger;
    private bool _started;

    public CompanionApplication
    (
        IServiceProvider services,
        IPathService paths,
        ITrayService tray,
        IMonitorService monitor,
        IWindowService windows,
        IMainThreadService mainThread,
        IThemeService theme,
        IColourService colours,
        ISingleInstanceService singleInstance,
        ExceptionReporter exceptions,
        ILogger<CompanionApplication> logger
    )
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(colours);
        ArgumentNullException.ThrowIfNull(singleInstance);
        ArgumentNullException.ThrowIfNull(exceptions);
        exceptions.Attach();
        _services = services;
        _paths = paths;
        _tray = tray;
        _monitor = monitor;
        _windows = windows;
        _mainThread = mainThread;
        _logger = logger;
        singleInstance.ActivationRequested += OnActivationRequested;
        InitializeComponent();
        theme.Attach();
        colours.Attach();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Window window = _services.GetRequiredService<SettingsWindow>();

        if (!_started)
        {
            _started = true;
            MainThread.BeginInvokeOnMainThread(StartServices);
        }

        return window;
    }

    private void OnActivationRequested(object? sender, EventArgs e)
        => _mainThread.Post(_windows.ShowSettings);

    private void StartServices()
    {
        _logger.AppStarted(ThisAssembly.Info.InformationalVersion, PathUtils.ForLog(_paths.DataDirectory));

        LogDataFolderMove();
        bool showSettings = false;

        if (!_paths.IsDataWritable)
        {
            _logger.DataNotWritable(PathUtils.ForLog(_paths.DataDirectory));
            showSettings = true;
        }
        else if (!_paths.IsLogDirectoryWritable)
        {
            _logger.LogDirectoryNotWritable(PathUtils.ForLog(_paths.LogDirectory));
            showSettings = true;
        }

        // Without a tray icon the settings window is the only way left to reach the app and its Exit button.
        if (!_tray.Show())
            showSettings = true;

        if (showSettings)
            _windows.ShowSettings();

        _monitor.Start();
    }

    /// <summary>
    /// The take-over runs before there is a log, so its result is written here.
    /// </summary>
    private void LogDataFolderMove()
    {
        if (_paths.DataFolderMove is not DataFolderMove move)
            return;

        string oldDirectory = PathUtils.ForLog(move.OldDirectory);
        string newDirectory = PathUtils.ForLog(move.NewDirectory);

        switch (move.Result)
        {
            case DataFolderMoveResult.TakenOver:
                _logger.DataFolderTakenOver(oldDirectory, newDirectory);
                break;

            case DataFolderMoveResult.Kept:
                _logger.OldDataFolderKept(oldDirectory, newDirectory);
                break;

            case DataFolderMoveResult.Failed:
                _logger.DataFolderNotTakenOver(oldDirectory, newDirectory);
                break;

            case DataFolderMoveResult.NothingToDo:
            default:
                break;
        }
    }
}
