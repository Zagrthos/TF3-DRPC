using Microsoft.Maui.Controls;

using Tf3Drpc.Core.ViewModels.Settings;

namespace Tf3Drpc.App.Views.Settings;

/// <summary>
/// The settings window's only page.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed partial class SettingsPage : ContentPage
#pragma warning restore CA1812
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
