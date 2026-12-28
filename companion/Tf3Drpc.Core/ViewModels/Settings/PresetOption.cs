using System;

using Tf3Drpc.Core.Enums.Presence;

namespace Tf3Drpc.Core.ViewModels.Settings;

/// <summary>
/// One entry of the preset picker: a preset with its display name and the description for its tooltip.
/// </summary>
internal sealed record class PresetOption : IDescribedOption
{
    /// <summary>
    /// The preset this entry selects.
    /// </summary>
    public required PresencePreset Preset { get; init; }

    /// <summary>
    /// The text shown in the picker.
    /// </summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// Builds what the preset would show on Discord with the current values.
    /// </summary>
    public required Func<string?> Describe { get; init; }

    public string? Description
        => Describe();
}
