using Foundation;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The Objective-C target of the window's close button: it hides the window, so the app keeps running.
/// </summary>
[Register("Tf3DrpcCloseTarget")]
internal sealed class CloseTarget(MacWindowService owner) : NSObject
{
    // AppKit also calls an action method that takes no sender.
    public const string CloseAction = "hideWindow";

    [Export(CloseAction)]
    public void HideWindow()
        => owner.Hide();
}
