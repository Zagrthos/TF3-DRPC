using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Utilities.General;
using Tf3Drpc.Core.Utilities.Translation;

namespace Tf3Drpc.Core.Services.Translation;

/// <summary>
/// The 13 languages of the game and the resolution of the language setting.
/// </summary>
internal static class LanguageCatalog
{
    private static readonly LanguageInfo[] Languages =
    [
        new() { Code = "de", NativeName = "Deutsch", Culture = CultureInfo.GetCultureInfo("de-DE") },
        new() { Code = "en", NativeName = "English", Culture = CultureInfo.GetCultureInfo("en-US") },
        new() { Code = "es", NativeName = "Español", Culture = CultureInfo.GetCultureInfo("es-ES") },
        new() { Code = "fr", NativeName = "Français", Culture = CultureInfo.GetCultureInfo("fr-FR") },
        new() { Code = "it", NativeName = "Italiano", Culture = CultureInfo.GetCultureInfo("it-IT") },
        new() { Code = "ja", NativeName = "日本語", Culture = CultureInfo.GetCultureInfo("ja-JP") },
        new() { Code = "ko", NativeName = "한국어", Culture = CultureInfo.GetCultureInfo("ko-KR") },
        new() { Code = "nl", NativeName = "Nederlands", Culture = CultureInfo.GetCultureInfo("nl-NL") },
        new() { Code = "pl", NativeName = "Polski", Culture = CultureInfo.GetCultureInfo("pl-PL") },
        new() { Code = "pt_BR", NativeName = "Português (Brasil)", Culture = CultureInfo.GetCultureInfo("pt-BR") },
        new() { Code = "ru", NativeName = "Русский", Culture = CultureInfo.GetCultureInfo("ru-RU") },
        new() { Code = "zh_CN", NativeName = "简体中文", Culture = CultureInfo.GetCultureInfo("zh-CN") },
        new() { Code = "zh_TW", NativeName = "繁體中文", Culture = CultureInfo.GetCultureInfo("zh-TW") }
    ];

    /// <summary>
    /// All languages in display order.
    /// </summary>
    public static IReadOnlyList<LanguageInfo> All
        => Languages;

    /// <summary>
    /// Finds a language by its code (ordinal, case-sensitive).
    /// </summary>
    public static bool TryGet(string? code, out LanguageInfo language)
    {
        for (int i = 0; i < Languages.Length; i++)
        {
            if (string.Equals(Languages[i].Code, code, StringComparison.Ordinal))
            {
                language = Languages[i];

                return true;
            }
        }

        language = Languages[1];

        return false;
    }

    /// <summary>
    /// Tells whether a settings value is <c language="text">game</c> or a known language code.
    /// </summary>
    public static bool IsValidSetting(string? setting)
        => string.Equals(setting, LanguageConstants.GameSetting, StringComparison.Ordinal) || TryGet(setting, out LanguageInfo _);

    /// <summary>
    /// Resolves the language setting. <c language="text">game</c> uses the game language, anything unknown gives English.
    /// </summary>
    public static LanguageInfo Resolve(string? setting, string? gameLanguageCode)
    {
        string? code = (string.Equals(setting, LanguageConstants.GameSetting, StringComparison.Ordinal))
            ? gameLanguageCode
            : setting;

        _ = TryGet(code, out LanguageInfo language);

        return language;
    }

    /// <summary>
    /// Reads <c language="lua">language.code</c> from the text of the game's <c language="text">profile.lua</c>.
    /// </summary>
    public static bool TryReadLanguageCode(string profileText, out string code)
    {
        ArgumentNullException.ThrowIfNull(profileText);

        Match? match = RegexUtils.MatchLanguageCode(LuaUtils.StripComments(profileText));
        code = match?.Groups["code"].Value ?? string.Empty;

        return match is not null;
    }
}
