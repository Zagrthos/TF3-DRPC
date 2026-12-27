using Microsoft.Maui;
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
    private static readonly PropertyMapper<ISwitch, MacSwitchHandler> UnpaintedMapper = new(Mapper)
    {
        // MAUI paints the first inner view of a switch that is off. In the Mac idiom that view holds the native control, so a grey box would stand around it.
        // Delete the mapper when the project takes a version of MAUI with https://github.com/dotnet/maui/pull/40936 (2026-12-28).
        [nameof(ISwitch.TrackColor)] = static (_, _) => { }
    };

    public MacSwitchHandler()
        : base(UnpaintedMapper)
    { }

    protected override UISwitch CreatePlatformView()
    {
        UISwitch platformView = base.CreatePlatformView();
        platformView.PreferredStyle = UISwitchStyle.Sliding;

        return platformView;
    }
}
