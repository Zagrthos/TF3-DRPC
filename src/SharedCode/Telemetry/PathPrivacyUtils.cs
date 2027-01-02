#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace SharedCode.Telemetry;

/// <summary>
/// Replaces folders whose path can name a person, such as the user profile directory, in a text that is about to leave the computer or to be shown.
/// </summary>
internal static class PathPrivacyUtils
{
    private static readonly string UserProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>
    /// Replaces <paramref name="folder"/>, written with either separator or escaped backslashes and in any casing, in <paramref name="text"/> with <paramref name="placeholder"/>.
    /// </summary>
    /// <returns>The text without the folder, or <paramref name="text"/> itself when it does not hold it.</returns>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? ReplaceFolder(string? text, string? folder, string placeholder)
    {
        ArgumentNullException.ThrowIfNull(placeholder);

        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(folder))
            return text;

        string trimmed = folder.TrimEnd('\\', '/');
        if (trimmed.Length is 0)
            return text;

        string forwardSlashes = trimmed.Replace('\\', '/');
        string backslashes = trimmed.Replace('/', '\\');
        string escapedBackslashes = backslashes.Replace("""\""", """\\""", StringComparison.Ordinal);

        // The folder as it is given comes first, because it can mix both separators.
        string result = ReplaceSpelling(text, trimmed, placeholder);
        result = ReplaceSpelling(result, forwardSlashes, placeholder);
        result = ReplaceSpelling(result, backslashes, placeholder);
        return ReplaceSpelling(result, escapedBackslashes, placeholder);
    }

    /// <summary>
    /// Replaces the user profile directory of the current user in <paramref name="text"/> with <paramref name="placeholder"/>.
    /// </summary>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? ReplaceUserProfile(string? text, string placeholder = "%USERPROFILE%")
        => ReplaceFolder(text, UserProfile, placeholder);

    /// <summary>
    /// Replaces <paramref name="spelling"/> in <paramref name="text"/> with <paramref name="placeholder"/> wherever the name of the folder ends with it.
    /// </summary>
    private static string ReplaceSpelling(string text, string spelling, string placeholder)
    {
        StringBuilder? result = null;
        int copied = 0;
        int index = text.IndexOf(spelling, StringComparison.OrdinalIgnoreCase);
        while (index is >= 0)
        {
            int end = index + spelling.Length;
            if (!ContinuesName(text, end))
            {
                result ??= new();
                result.Append(text, copied, index - copied).Append(placeholder);
                copied = end;
            }

            index = text.IndexOf(spelling, end, StringComparison.OrdinalIgnoreCase);
        }

        return (result is null) ? text : result.Append(text, copied, text.Length - copied).ToString();
    }

    /// <summary>
    /// Whether the text from <paramref name="index"/> on continues the folder name before it.
    /// </summary>
    // Only a letter or digit continues a name, also after a run of '.', '_' and '-', so a folder with ".old" after the name is
    // another one, while a dot alone ends a sentence. A name may hold spaces and other characters too, but messages write
    // them directly after a path, and hiding too much there is better than sending the user name.
    private static bool ContinuesName(string text, int index)
    {
        while (index < text.Length)
        {
            char character = text[index];
            if (char.IsLetterOrDigit(character))
                return true;

            if (character is not ('.' or '_' or '-'))
                return false;

            index++;
        }

        return false;
    }
}
