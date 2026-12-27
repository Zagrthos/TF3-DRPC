using System.Collections.Generic;

using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Translation;

namespace Tf3Drpc.App.Services.Translation;

/// <summary>
/// The game's texts, the app's own texts and the languages.
/// </summary>
internal interface ITranslationService : ILanguageResolver
{
    /// <summary>
    /// The 13 languages.
    /// </summary>
    public IReadOnlyList<LanguageInfo> Languages { get; }

    /// <summary>
    /// The game's texts for the chosen language, as last loaded.
    /// </summary>
    public GameTexts GameTexts { get; }

    /// <summary>
    /// The game's texts in the game's own language, as last loaded. They are the same instance as <see cref="GameTexts"/> when both languages are the same.
    /// </summary>
    public GameTexts GameLanguageTexts { get; }

    /// <summary>
    /// Returns an own text in a language.
    /// </summary>
    public string GetOwnText(OwnText text, LanguageInfo language);
}
