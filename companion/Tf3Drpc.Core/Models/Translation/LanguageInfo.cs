using System.Globalization;

namespace Tf3Drpc.Core.Models.Translation;

/// <summary>
/// One of the game's languages with its native name and culture.
/// </summary>
internal sealed record class LanguageInfo
{
    public required string Code { get; init; }

    public required string NativeName { get; init; }

    public required CultureInfo Culture { get; init; }
}
