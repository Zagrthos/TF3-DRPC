using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Translation;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Translation;

/// <summary>
/// Tests of <see cref="LanguageCatalog"/>, which lists the supported languages, resolves the language setting and reads the game language from the game profile.
/// </summary>
public sealed class LanguageCatalogTests
{
    /// <summary>
    /// The catalogue lists the 13 supported languages in order, each with its game code, native name and culture, from "de" and "Deutsch" to "zh_TW" and "繁體中文".
    /// </summary>
    [Fact]
    public void CatalogHasThe13Languages()
    {
        string[] codes = ["de", "en", "es", "fr", "it", "ja", "ko", "nl", "pl", "pt_BR", "ru", "zh_CN", "zh_TW"];
        string[] cultures = ["de-DE", "en-US", "es-ES", "fr-FR", "it-IT", "ja-JP", "ko-KR", "nl-NL", "pl-PL", "pt-BR", "ru-RU", "zh-CN", "zh-TW"];
        string[] names =
        [
            "Deutsch", "English", "Español", "Français", "Italiano", "日本語", "한국어", "Nederlands",
            "Polski", "Português (Brasil)", "Русский", "简体中文", "繁體中文"
        ];

        IReadOnlyList<LanguageInfo> all = LanguageCatalog.All;

        Assert.Equal(13, all.Count);

        Assert.Equal<string>(codes, all.Select(static language => language.Code), StringComparer.Ordinal);
        Assert.Equal<string>(names, all.Select(static language => language.NativeName), StringComparer.Ordinal);
        Assert.Equal<string>(cultures, all.Select(static language => language.Culture.Name), StringComparer.Ordinal);
    }

    /// <summary>
    /// The culture of a resolved language is the culture of that language, here pt-BR for "pt_BR".
    /// </summary>
    [Fact]
    public void ResolvedCultureIsTheLanguagesCulture()
        => Assert.Equal(CultureInfo.GetCultureInfo("pt-BR"), LanguageCatalog.Resolve("pt_BR", gameLanguageCode: null).Culture);

    /// <summary>
    /// The setting "game" gives the language of the game, whose code keeps its capital letters.
    /// </summary>
    [Fact]
    public void ResolveGivesTheLanguageOfTheGame()
        => Assert.Equal("pt_BR", LanguageCatalog.Resolve("game", "pt_BR").Code);

    /// <summary>
    /// A game language that is unknown, missing or empty falls back to English, and so does a setting that is missing or wrongly capitalised, whatever the language of the game is.
    /// </summary>
    [Theory]
    [InlineData("game", "xx")]
    [InlineData("game", null)]
    [InlineData("game", "")]
    [InlineData(null, "de")]
    [InlineData("DE", "fr")]
    public void ResolveFallsBackToEnglish(string? setting, string? gameCode)
    {
        LanguageInfo language = LanguageCatalog.Resolve(setting, gameCode);

        Assert.Equal("en", language.Code);
    }

    /// <summary>
    /// The setting "game" is valid, while the name of a culture and <see langword="null"/> are not.
    /// </summary>
    [Theory]
    [InlineData("game", true)]
    [InlineData("zh-CN", false)]
    [InlineData(null, false)]
    public void IsValidSetting(string? setting, bool expected)
        => Assert.Equal(expected, LanguageCatalog.IsValidSetting(setting));

    /// <summary>
    /// A profile text with a language block yields its language code, also without spaces, with tabs and line breaks around it, behind a nested code and without the closing brace.
    /// </summary>
    [Theory]
    [InlineData("""language={code="fr"}""", "fr")]
    [InlineData("language\t=\t{\r\n\t\tcode\t=\t\"zh_CN\"\r\n}", "zh_CN")]
    [InlineData("""language = { mod = { code = "nested" }, code = "ko" }""", "ko")]
    [InlineData("""other = { code = "xx" }, language = { code = "ja" }""", "ja")]
    [InlineData("language = { code = \"de\"", "de")]
    public void ProfileTextWithLanguageCode(string text, string expected)
    {
        bool read = LanguageCatalog.TryReadLanguageCode(text, out string code);

        Assert.True(read);
        Assert.Equal(expected, code);
    }

    /// <summary>
    /// An empty text, a language that is not a block, another key, and a language block without a code or with one that is no string, give no code and an empty result.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("language = \"de\"")]
    [InlineData("""languages = { code = "de" }""")]
    [InlineData("""language = { mod = { "" } }""")]
    [InlineData("language = { code = 5 }")]
    public void ProfileTextWithoutLanguageCode(string text)
    {
        Assert.False(LanguageCatalog.TryReadLanguageCode(text, out string code));
        Assert.Empty(code);
    }

    /// <summary>
    /// Lua comments, quoted strings and long strings are skipped correctly, so a commented-out language never counts and a double hyphen inside a string does not start a comment.
    /// </summary>
    [Theory]
    [InlineData("profile = {\n    -- language = { code = \"fr\" },\n    language = { code = \"de\" },\n}")]
    [InlineData("--[==[\nlanguage = { code = \"fr\" }\n]] still comment\n]==] language = { code = \"de\" }")]
    [InlineData("language = { --[[ x ]] code = \"de\" -- \"fr\"\n}")]
    [InlineData("""name = "a--b" language = { code = "de" }""")]
    [InlineData("""name = 'it\'s -- x' language = { code = "de" }""")]
    [InlineData("--[ not long\nlanguage = { code = \"de\" }")]
    [InlineData("""x = [[ -- kept ]] language = { code = "de" }""")]
    public void ProfileTextIgnoresLuaComments(string text)
    {
        Assert.True(LanguageCatalog.TryReadLanguageCode(text, out string code));
        Assert.Equal("de", code);
    }

    /// <summary>
    /// A language block that is only inside a line comment or an unterminated block comment gives no code.
    /// </summary>
    [Theory]
    [InlineData("""-- language = { code = "fr" }""")]
    [InlineData("""--[[ language = { code = "fr" }""")]
    public void ProfileTextWithOnlyCommentedLanguageHasNoCode(string text)
        => Assert.False(LanguageCatalog.TryReadLanguageCode(text, out string _));
}
