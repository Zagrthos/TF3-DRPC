using System;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Reaches the screen reader of the system through the settings window.
/// </summary>
internal interface IScreenReaderService
{
    /// <summary>
    /// Raised on the thread of the user interface each time the window has come on the screen.
    /// </summary>
    public event EventHandler? WindowShown;

    /// <summary>
    /// Whether the window is on the screen. An announcement is only heard while it is.
    /// </summary>
    public bool IsWindowShown { get; }

    /// <summary>
    /// Has the message spoken without a move of the focus.
    /// </summary>
    public void Announce(string message);
}
