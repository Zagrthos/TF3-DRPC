using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Discord;
using Tf3Drpc.Core.Structs.Discord;

namespace Tf3Drpc.Core.Utilities.Discord;

/// <summary>
/// Encodes and decodes the frames of the Discord IPC protocol.
/// </summary>
internal static class DiscordFrameUtils
{
    public static byte[] Encode(DiscordOpcode opcode, ReadOnlySpan<byte> payload)
    {
        byte[] buffer = new byte[DiscordIpcConstants.HeaderBytes + payload.Length];
#pragma warning disable MA0181 // An enum and its number convert only with a cast (2026-12-27)
        BinaryPrimitives.WriteInt32LittleEndian(buffer, (int)opcode);
#pragma warning restore MA0181
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(4), payload.Length);
        payload.CopyTo(buffer.AsSpan(DiscordIpcConstants.HeaderBytes));

        return buffer;
    }

    /// <summary>
    /// Reads one frame. End of stream, an unknown opcode or an oversized length give <see langword="null"/>.
    /// </summary>
    public static async ValueTask<DiscordFrame?> ReadAsync(Stream stream, CancellationToken cancellationToken)
    {
        byte[] header = new byte[DiscordIpcConstants.HeaderBytes];

        try
        {
            await stream.ReadExactlyAsync(header, cancellationToken);

#pragma warning disable MA0181 // An enum and its number convert only with a cast (2026-12-27)
            DiscordOpcode opcode = (DiscordOpcode)BinaryPrimitives.ReadInt32LittleEndian(header);
#pragma warning restore MA0181
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4));

            if (!Enum.IsDefined(opcode) || (length is > DiscordIpcConstants.MaxFrameBytes))
                return null;

            byte[] payload = new byte[length];
            await stream.ReadExactlyAsync(payload, cancellationToken);

            return new DiscordFrame() { Opcode = opcode, Payload = payload };
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }
}
