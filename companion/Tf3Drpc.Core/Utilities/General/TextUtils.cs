using System;
using System.Globalization;
using System.Text;

namespace Tf3Drpc.Core.Utilities.General;

/// <summary>
/// Helpers for plain text.
/// </summary>
internal static class TextUtils
{
    /// <summary>
    /// Cuts a text to at most the given length without splitting a surrogate pair.
    /// </summary>
    public static string CutToLength(string text, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length <= maxLength)
            return text;

        int length = (char.IsHighSurrogate(text[maxLength - 1])) ? (maxLength - 1) : maxLength;

        return text[..length];
    }

    /// <summary>
    /// Turns untrusted text into one plain line: drops control and direction-control characters, turns every run of white space into one space and trims both ends.
    /// </summary>
    /// <remarks>
    /// Other format characters stay, because emoji need the zero-width joiner.
    /// </remarks>
    public static string ToPlainLine(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        StringBuilder builder = new(text.Length);
        bool pendingSpace = false;

        for (int i = 0; i < text.Length; i++)
        {
            char character = text[i];

            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;

                continue;
            }

            if (char.IsControl(character) || IsDirectionControl(character))
                continue;

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Cuts a text to at most the given number of UTF-8 bytes at a text-element boundary, so that no character is split.
    /// </summary>
    public static string CutToUtf8Bytes(string text, int maxBytes)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
            return text;

        ReadOnlySpan<char> rest = text;
        int length = 0;
        int bytes = 0;

        while (!rest.IsEmpty)
        {
            int element = StringInfo.GetNextTextElementLength(rest);
            int elementBytes = Encoding.UTF8.GetByteCount(rest[..element]);

            if ((bytes + elementBytes) > maxBytes)
                break;

            bytes += elementBytes;
            length += element;
            rest = rest[element..];
        }

        return text[..length];
    }

    private static bool IsDirectionControl(char character)
        => character is '\u061C' or '\u200E' or '\u200F' or (>= '\u202A' and <= '\u202E') or (>= '\u2066' and <= '\u2069');
}
