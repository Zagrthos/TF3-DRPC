using System;

using Microsoft.Maui.Graphics;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Knows whether the system asks for more contrast: a contrast theme on Windows, "Increase contrast" on the Mac.
/// </summary>
internal interface IContrastService
{
    /// <summary>
    /// Raised when the contrast goes on or off, or the colours that the user chose change. It may come on any thread.
    /// </summary>
    public event EventHandler? Changed;

    public bool IsOn { get; }

    /// <summary>
    /// The colour that the user's system gives the named colour of the program while <see cref="IsOn"/>, or <see langword="null"/> where the program brings a contrast set of its own.
    /// </summary>
    public Color? GetSystemColour(string name);
}
