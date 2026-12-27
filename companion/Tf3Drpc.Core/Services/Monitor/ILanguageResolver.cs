using Tf3Drpc.Core.Models.Translation;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Resolves the language and loads the game's texts.
/// </summary>
internal interface ILanguageResolver
{
    /// <summary>
    /// Resolves the language setting against the game language.
    /// </summary>
    public LanguageInfo Resolve(string setting, string? gameLanguageCode);

    /// <summary>
    /// Reads the game's language code from its <c language="text">profile.lua</c>.
    /// </summary>
    public string? ReadGameLanguageCode(string? profilePath);

    /// <summary>
    /// Loads the game's texts for the chosen language and for the game language. Without a file they are English. Does nothing if already loaded.
    /// </summary>
    public void LoadGameTexts(string? gameDirectory, LanguageInfo language, LanguageInfo gameLanguage);
}
