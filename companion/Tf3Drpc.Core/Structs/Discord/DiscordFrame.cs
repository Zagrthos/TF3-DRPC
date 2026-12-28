using System;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.Discord;

namespace Tf3Drpc.Core.Structs.Discord;

/// <summary>
/// One frame of the Discord IPC protocol.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct DiscordFrame
{
    public DiscordOpcode Opcode { get; init; }
    public ReadOnlyMemory<byte> Payload { get; init; }

    /// <summary>
    /// The compiler would compare the memory of the payload by its place and not by its bytes.
    /// </summary>
    public bool Equals(DiscordFrame other)
        => (Opcode == other.Opcode)
            && Payload.Span.SequenceEqual(other.Payload.Span);

    public override int GetHashCode()
        => HashCode.Combine(Opcode, Payload.Length);
}
