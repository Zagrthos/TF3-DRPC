using Microsoft.Maui.Controls;

namespace Tf3Drpc.App.Views.Settings;

/// <summary>
/// The settings window: its size, title bar and its only page.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed partial class SettingsWindow : Window
#pragma warning restore CA1812
{
    public SettingsWindow(SettingsPage page)
    {
        InitializeComponent();
        Page = page;
    }
}
