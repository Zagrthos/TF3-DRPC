using System;
using System.Collections.Generic;
using System.Text;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Utilities.Game;

/// <summary>
/// Reads Valve's text format for key-value files, which Steam uses for <c language="text">libraryfolders.vdf</c>.
/// </summary>
internal static class KeyValuesUtils
{
    /// <summary>
    /// Returns the value of every pair with the given key at any depth, in file order. A broken text gives what could be read before the break and never throws.
    /// </summary>
    public static IReadOnlyList<string> CollectValues(string text, string key)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrEmpty(key);

        List<string> values = [];
        string? pendingKey = null;
        int position = 0;

        while (TryReadToken(text, ref position, out string? token))
        {
            if (token is null)
            {
                // A brace ends the pair in progress: the key before it names a block, not a value.
                pendingKey = null;
            }
            else if (pendingKey is null)
            {
                pendingKey = token;
            }
            else
            {
                if (string.Equals(pendingKey, key, StringComparison.OrdinalIgnoreCase))
                    values.Add(token);

                pendingKey = null;
            }
        }

        return values;
    }

    /// <summary>
    /// A string token comes back as its text and a brace as null. False means the end of the text.
    /// </summary>
    private static bool TryReadToken(string text, ref int position, out string? token)
    {
        token = null;

        while (position < text.Length)
        {
            char character = text[position];

            if (char.IsWhiteSpace(character))
            {
                position++;
            }
            else if (text.AsSpan(position).StartsWith(KeyValuesConstants.CommentStart, StringComparison.Ordinal))
            {
                int lineLength = text.AsSpan(position).IndexOf('\n');
                position = (lineLength is < 0) ? text.Length : (position + lineLength + 1);
            }
            else if (character is KeyValuesConstants.BlockStart or KeyValuesConstants.BlockEnd)
            {
                position++;

                return true;
            }
            else if (character is KeyValuesConstants.Quote)
            {
                position++;
                token = ReadQuoted(text, ref position);

                return true;
            }
            else
            {
                token = ReadUnquoted(text, ref position);

                return true;
            }
        }

        return false;
    }

    private static string ReadQuoted(string text, ref int position)
    {
        StringBuilder builder = new();

        while (position < text.Length)
        {
            char character = text[position++];

            if (character is KeyValuesConstants.Quote)
                break;

            if ((character is KeyValuesConstants.Escape) && (position < text.Length))
            {
                char escaped = text[position++];
                builder.Append(escaped switch
                {
                    'n' => '\n',
                    't' => '\t',
                    _ => escaped
                });
            }
            else
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static string ReadUnquoted(string text, ref int position)
    {
        int start = position;

        while ((position < text.Length) && IsUnquotedCharacter(text[position]))
        {
            position++;
        }

        return text[start..position];
    }

    private static bool IsUnquotedCharacter(char character)
        => !char.IsWhiteSpace(character) && (character is not (KeyValuesConstants.Quote or KeyValuesConstants.BlockStart or KeyValuesConstants.BlockEnd));
}
