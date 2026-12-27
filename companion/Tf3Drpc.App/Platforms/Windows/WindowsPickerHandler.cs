using Microsoft.UI.Xaml.Controls;

using MauiHandlers = Microsoft.Maui.Handlers;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Creates pickers whose closed drop-down ignores the mouse wheel, so the wheel scrolls the page instead of changing the setting, and whose entries show a tooltip when their item describes itself.
/// </summary>
#pragma warning disable CA1812 // Avoid uninstantiated internal classes
internal sealed class WindowsPickerHandler : MauiHandlers.PickerHandler
#pragma warning restore CA1812
{
    protected override ComboBox CreatePlatformView()
        => new WheelPassingComboBox();

    protected override void ConnectHandler(ComboBox platformView)
    {
        base.ConnectHandler(platformView);

        if (platformView is WheelPassingComboBox comboBox)
            comboBox.Picker = VirtualView as Microsoft.Maui.Controls.Picker;
    }

    protected override void DisconnectHandler(ComboBox platformView)
    {
        if (platformView is WheelPassingComboBox comboBox)
            comboBox.Picker = null;

        base.DisconnectHandler(platformView);
    }
}
