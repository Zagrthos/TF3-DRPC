using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Media;

using WinRT;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// The automation peers of WinUI, through which a screen reader sees a window.
/// </summary>
internal static class AutomationPeerUtils
{
    /// <summary>
    /// Creates the peer of the first element below <paramref name="parent"/> that has one. WinUI creates a peer only when somebody asks for it.
    /// </summary>
    // MAUI's MauiButtonAutomationPeer finds the text of a button through a cast to this type, which Native AOT drops otherwise.
    // The attribute can go once MAUI names the type itself (11.0.0 does not, 2026-12-28).
    [DynamicWindowsRuntimeCast(typeof(TextBlockAutomationPeer))]
    public static bool TryCreateBelow(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, i);

            if ((child is UIElement element && FrameworkElementAutomationPeer.CreatePeerForElement(element) is not null) || TryCreateBelow(child))
                return true;
        }

        return false;
    }
}
