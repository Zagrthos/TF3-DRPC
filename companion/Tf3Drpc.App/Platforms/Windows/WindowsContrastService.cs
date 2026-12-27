using System;

using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using Microsoft.UI.System;
using Microsoft.UI.Xaml;

using Tf3Drpc.App.Constants;
using Tf3Drpc.App.Services.General;

using Windows.UI.ViewManagement;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Follows the contrast theme of Windows and gives the colours that the user chose for it.
/// </summary>
internal sealed class WindowsContrastService : IContrastService
{
    private readonly UISettings _settings = new();
    private ThemeSettings? _themeSettings;

    public event EventHandler? Changed;

    public bool IsOn
        => _themeSettings?.HighContrast ?? false;

    /// <summary>
    /// Takes the window after it was created, because Windows tells a desktop app of a contrast theme only through one.
    /// </summary>
    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _themeSettings = ThemeSettings.CreateForWindowId(window.AppWindow.Id);
        _themeSettings.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);

        // The user can also edit a colour of the theme that is on, and the theme settings name only the theme.
        _settings.ColorValuesChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public Color? GetSystemColour(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        UIElementType element = (name.EndsWith(ColourConstants.BackgroundSuffix, StringComparison.Ordinal))
            ? UIElementType.Window
            : UIElementType.WindowText;

        return _settings.UIElementColor(element).ToColor();
    }
}
