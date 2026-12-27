using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.Discord;

namespace Tf3Drpc.Core.Structs.Discord;

/// <summary>
/// One frame of the Discord IPC protocol.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct DiscordFrame : IEquatable<DiscordFrame>
{
    public DiscordOpcode Opcode { get; init; }

    public ReadOnlyMemory<byte> Payload { get; init; }

    public bool Equals(DiscordFrame other)
        => (Opcode == other.Opcode) &&
            Payload.Span.SequenceEqual(other.Payload.Span);

    public override bool Equals([NotNullWhen(true)] object? obj)
        => (obj is DiscordFrame other) && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(Opcode, Payload.Length);

    public static bool operator ==(in DiscordFrame left, in DiscordFrame right)
        => left.Equals(right);

    public static bool operator !=(in DiscordFrame left, in DiscordFrame right)
        => !left.Equals(right);
}
