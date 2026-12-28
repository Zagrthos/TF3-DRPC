namespace Tf3Drpc.Core.ViewModels.Settings;

/// <summary>
/// One entry of the language picker: <c language="text">game</c> or a language code with its display name.
/// </summary>
internal sealed record class LanguageOption
{
    /// <summary>
    /// The language setting this entry selects.
    /// </summary>
    public required string Code { get; init; }

    /// <summary>
    /// The text shown in the picker.
    /// </summary>
    public required string DisplayName { get; init; }
}
