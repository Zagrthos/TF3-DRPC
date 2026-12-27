using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using System.Text;
using System.Text.Unicode;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Services.Translation;

/// <summary>
/// Reads the msgid to msgstr pairs of a GNU gettext .mo file.
/// </summary>
internal static class MoReader
{
    /// <summary>
    /// Parses .mo data. Corrupt or oversized data, or rows that name more text than the file holds, gives <see langword="false"/>.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> data, [NotNullWhen(true)] out IReadOnlyDictionary<string, string>? entries)
    {
        entries = null;

        if (data.Length is < TranslationConstants.MoHeaderBytes or > TranslationConstants.MaxMoFileBytes)
            return false;

        uint magic = BinaryPrimitives.ReadUInt32LittleEndian(data);
        bool littleEndian = magic is TranslationConstants.MoMagicLittleEndian;

        if (!littleEndian && (magic is not TranslationConstants.MoMagicBigEndian))
            return false;

        uint revision = ReadUInt32(data, 4, littleEndian);
        uint count = ReadUInt32(data, 8, littleEndian);
        uint originalTable = ReadUInt32(data, 12, littleEndian);
        uint translationTable = ReadUInt32(data, 16, littleEndian);
        long rows = count;
        long tableBytes = rows * TranslationConstants.MoTableEntryBytes;

        bool tablesFit = (originalTable + tableBytes <= data.Length)
            && (translationTable + tableBytes <= data.Length);

        if (((revision >> 16) is not 0) || !tablesFit)
            return false;

        long readBytes = 0;
        Dictionary<string, string> result = [with(int.CreateChecked(uint.Min(count, TranslationConstants.MaxInitialEntryCapacity)), StringComparer.Ordinal)];

        for (long row = 0; row < rows; row++)
        {
            long entryOffset = row * TranslationConstants.MoTableEntryBytes;

            if (!TryReadString(data, originalTable + entryOffset, littleEndian, out ReadOnlySpan<byte> original)
                || !TryReadString(data, translationTable + entryOffset, littleEndian, out ReadOnlySpan<byte> translation))
            {
                return false;
            }

            if (original.IsEmpty || translation.IsEmpty)
                continue;

            // Each text counts before it is looked at, because many rows can point to the same long text.
            readBytes += original.Length;

            if (readBytes > data.Length)
                return false;

            // A text with a wrong byte would show a replacement character, so its entry counts as missing.
            bool skip = (original.IndexOfAny(TranslationConstants.NulByte, TranslationConstants.ContextSeparatorByte) is >= 0)
                || !Utf8.IsValid(original);

            if (skip)
                continue;

            string key = Encoding.UTF8.GetString(original);

            if (result.ContainsKey(key))
                continue;

            readBytes += translation.Length;

            if (readBytes > data.Length)
                return false;

            if (!Utf8.IsValid(translation))
                continue;

            result[key] = Encoding.UTF8.GetString(translation);
        }

        entries = result;

        return true;
    }

    /// <summary>
    /// Reads a .mo file. A missing, unreadable, oversized or corrupt file gives <see langword="false"/>.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The file is local, and the loop of the monitor reads it on a thread of its own (2026-12-27).")]
    public static bool TryReadFile(string path, [NotNullWhen(true)] out IReadOnlyDictionary<string, string>? entries)
    {
        entries = null;

        try
        {
            FileInfo info = new(path);

            if (!info.Exists || (info.Length is > TranslationConstants.MaxMoFileBytes))
                return false;

            byte[] data = File.ReadAllBytes(path);

            return TryParse(data, out entries);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset, bool littleEndian)
        => (littleEndian)
            ? BinaryPrimitives.ReadUInt32LittleEndian(data[offset..])
            : BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    private static bool TryReadString(ReadOnlySpan<byte> data, long tableEntry, bool littleEndian, out ReadOnlySpan<byte> text)
    {
        text = default;
        int entry = int.CreateChecked(tableEntry);
        uint length = ReadUInt32(data, entry, littleEndian);
        uint offset = ReadUInt32(data, entry + 4, littleEndian);

        long end = offset;
        end += length;

        if (end > data.Length)
            return false;

        text = data.Slice(int.CreateChecked(offset), int.CreateChecked(length));

        return true;
    }
}
