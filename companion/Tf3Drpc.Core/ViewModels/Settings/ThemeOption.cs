using Tf3Drpc.Core.Enums.Settings;

namespace Tf3Drpc.Core.ViewModels.Settings;

/// <summary>
/// One entry of the theme picker: a theme with its display name.
/// </summary>
internal sealed record class ThemeOption
{
    /// <summary>
    /// The theme this entry selects.
    /// </summary>
    public required ThemeMode Theme { get; init; }

    /// <summary>
    /// The text shown in the picker.
    /// </summary>
    public required string DisplayName { get; init; }
}
