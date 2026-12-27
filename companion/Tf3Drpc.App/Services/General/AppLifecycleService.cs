using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

using Tf3Drpc.App.Logging.General;
using Tf3Drpc.App.Services.Discord;
using Tf3Drpc.App.Services.Monitor;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Ends the app: stops the loop, clears the presence, then quits.
/// </summary>
#pragma warning disable CA1812 // Avoid uninstantiated internal classes
internal sealed class AppLifecycleService(IMonitorService monitor, IDiscordService discord, ILogger<AppLifecycleService> logger) : IAppLifecycleService
#pragma warning restore CA1812
{
    private readonly IMonitorService _monitor = monitor;
    private readonly IDiscordService _discord = discord;
    private readonly ILogger<AppLifecycleService> _logger = logger;
    private bool _exiting;

    public event EventHandler? Exiting;

    public async Task ExitAsync()
    {
        if (Interlocked.Exchange(ref _exiting, value: true))
            return;

        _logger.AppExiting();
        await _monitor.StopAsync();
        await _discord.DisposeAsync();
        await MainThread.InvokeOnMainThreadAsync(RaiseExitingAndQuit);
    }

    private void RaiseExitingAndQuit()
    {
        Exiting?.Invoke(this, EventArgs.Empty);
        Application.Current?.Quit();
    }
}
