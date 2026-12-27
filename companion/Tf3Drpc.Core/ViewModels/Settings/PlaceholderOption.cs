namespace Tf3Drpc.Core.ViewModels.Settings;

/// <summary>
/// One entry of the placeholder list: a placeholder with its explanation.
/// </summary>
internal sealed record class PlaceholderOption
{
    /// <summary>
    /// The placeholder as written in a template, without any marker.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The explanation in the current language.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Whether the placeholder is private, which the page then marks.
    /// </summary>
    public required bool IsPrivate { get; init; }
}
