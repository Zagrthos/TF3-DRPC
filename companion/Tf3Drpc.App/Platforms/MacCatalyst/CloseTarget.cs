using Foundation;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The Objective-C target of the window's close button: it hides the window, so the app keeps running.
/// </summary>
[Register("Tf3DrpcCloseTarget")]
internal sealed class CloseTarget(MacWindowService owner) : NSObject
{
    /// <summary>
    /// The name of the action method, which takes no sender because AppKit does not ask for one.
    /// </summary>
    public const string CloseAction = "hideWindow";

    [Export(CloseAction)]
    public void HideWindow()
        => owner.Hide();
}
