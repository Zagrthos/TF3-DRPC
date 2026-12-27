using System;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// The tray icon with its menu.
/// </summary>
internal interface ITrayService : IDisposable
{
    /// <summary>
    /// Creates the icon. Call it on the UI thread. Returns <see langword="false"/> when the icon could not be created.
    /// </summary>
    public bool Show();
}
