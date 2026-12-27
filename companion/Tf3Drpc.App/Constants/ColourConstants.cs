using System.Collections.Immutable;

namespace Tf3Drpc.App.Constants;

/// <summary>
/// The names of the program's own colours in the resources. <c language="text">CompanionApplication.xaml</c> holds each one with the suffixes below.
/// </summary>
internal static class ColourConstants
{
    public const string LightSuffix = "Light";
    public const string DarkSuffix = "Dark";

    /// <summary>
    /// The end of the name of a background, which a contrast theme of Windows paints unlike text and lines.
    /// </summary>
    public const string BackgroundSuffix = "BackgroundColour";

    /// <summary>
    /// The set for more contrast, before <see cref="LightSuffix"/> or <see cref="DarkSuffix"/>.
    /// </summary>
    public const string ContrastSuffix = "Contrast";

    public static readonly ImmutableArray<string> Names =
    [
        "WarningTextColour",
        "SecondaryTextColour",
        "SeparatorColour",
        "PreviewBorderColour",
        "PageBackgroundColour",
        "GroupBackgroundColour",
        "GroupBorderColour",
        "FieldBackgroundColour",
        "FieldBorderColour"
    ];
}
