using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

using Tf3Drpc.Core.ViewModels.Settings;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// A combo box that changes its selection with the wheel only while it is open, and gives its entries tooltips.
/// </summary>
internal sealed partial class WheelPassingComboBox : ComboBox
{
    public Microsoft.Maui.Controls.Picker? Picker { get; set; }

    protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
    {
        // WinUI would step through the items of a focused box and mark the event handled, so the page around it would stop scrolling.
        if (IsDropDownOpen)
            base.OnPointerWheelChanged(e);
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        // WinUI creates the entries only when it shows them, so this is the first place where one can get a tooltip.
        base.PrepareContainerForItemOverride(element, item);

        if (GetDescribedOption(element) is null)
        {
            ToolTipService.SetToolTip(element, value: null);

            return;
        }

        // WinUI reuses entries, so the tooltip and its handlers are created once per entry.
        if (ToolTipService.GetToolTip(element) is ToolTip)
            return;

        ToolTip toolTip = new();

        // The pointer enters before the tooltip's delay ends, and Opened covers a tooltip that opens first. The entry may show another item by then.
        toolTip.Opened += (_, _) => UpdateToolTip(element, toolTip);

        if (element is UIElement entry)
            entry.PointerEntered += (_, _) => UpdateToolTip(element, toolTip);

        ToolTipService.SetToolTip(element, toolTip);
    }

    private void UpdateToolTip(DependencyObject element, ToolTip toolTip)
    {
        string? description = GetDescribedOption(element)?.Description;

        if (string.IsNullOrEmpty(description))
        {
            toolTip.IsOpen = false;
            toolTip.Content = null;

            return;
        }

        toolTip.Content = description;
    }

    private IDescribedOption? GetDescribedOption(DependencyObject element)
    {
        // The combo box holds only the display texts of MAUI, so the described item comes from the source of the picker.
        int index = IndexFromContainer(element);

        if (Picker?.ItemsSource is not { } items || (index is < 0) || (index >= items.Count))
            return null;

        return items[index] as IDescribedOption;
    }
}
