using System;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Shows and hides the settings window.
/// </summary>
internal interface IWindowService
{
    /// <summary>
    /// Raised on the thread of the user interface each time the settings window has come on the screen and a screen reader can read it.
    /// </summary>
    public event EventHandler? Shown;

    /// <summary>
    /// Whether the settings window is on the screen and a screen reader can read it.
    /// </summary>
    public bool IsShown { get; }

    /// <summary>
    /// Shows the settings window and brings it to the front.
    /// </summary>
    public void ShowSettings();
}
