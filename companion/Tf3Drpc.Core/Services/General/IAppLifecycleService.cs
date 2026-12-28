using System;
using System.Threading.Tasks;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Ends the app in an orderly way.
/// </summary>
internal interface IAppLifecycleService
{
    /// <summary>
    /// Raised on the UI thread after the presence was cleared, just before the app quits.
    /// </summary>
    public event EventHandler? Exiting;

    /// <summary>
    /// Stops the loop, clears the presence, removes the tray icon and quits.
    /// </summary>
    public Task ExitAsync();
}
