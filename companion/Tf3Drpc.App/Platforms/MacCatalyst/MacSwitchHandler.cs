using Microsoft.Maui.Handlers;

using UIKit;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Shows a switch as a switch. In the Mac idiom UIKit draws one as a check box unless it is told otherwise.
/// </summary>
#pragma warning disable CA1812 // MAUI creates it (2026-12-28)
internal sealed class MacSwitchHandler : SwitchHandler
#pragma warning restore CA1812
{
    protected override UISwitch CreatePlatformView()
    {
        UISwitch platformView = base.CreatePlatformView();
        platformView.PreferredStyle = UISwitchStyle.Sliding;

        return platformView;
    }
}
