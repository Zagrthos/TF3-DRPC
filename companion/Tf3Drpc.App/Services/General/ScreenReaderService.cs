using System;

using Microsoft.Maui.Accessibility;

using Tf3Drpc.Core.Services.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Reaches the screen reader through MAUI, and knows from the window service when the settings window is there.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-28)
internal sealed class ScreenReaderService(IWindowService windows) : IScreenReaderService
#pragma warning restore CA1812
{
    private readonly IWindowService _windows = windows;

    public event EventHandler? WindowShown
    {
        add => _windows.Shown += value;
        remove => _windows.Shown -= value;
    }

    public bool IsWindowShown
        => _windows.IsShown;

    public void Announce(string message)
        => SemanticScreenReader.Default.Announce(message);
}
