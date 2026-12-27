using System.Globalization;

namespace Tf3Drpc.Core.Models.Translation;

/// <summary>
/// One of the game's languages with its native name and culture.
/// </summary>
internal sealed record LanguageInfo(string Code, string NativeName, CultureInfo Culture);
