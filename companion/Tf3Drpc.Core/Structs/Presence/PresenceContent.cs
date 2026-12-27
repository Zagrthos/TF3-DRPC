using System;
using System.Runtime.InteropServices;

namespace Tf3Drpc.Core.Structs.Presence;

/// <summary>
/// The texts, timer and store button of a Discord presence.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct PresenceContent
{
    /// <summary>
    /// The first line of the presence.
    /// </summary>
    public required string Details { get; init; }

    /// <summary>
    /// The second line of the presence, or null for none.
    /// </summary>
    public string? State { get; init; }

    /// <summary>
    /// The time the elapsed timer counts from, or null for none.
    /// </summary>
    public DateTimeOffset? StartTimestamp { get; init; }

    /// <summary>
    /// The hover text of the image; <see langword="null"/> means the default.
    /// </summary>
    public string? LargeImageText { get; init; }

    /// <summary>
    /// The label of the store button; <see langword="null"/> means no button.
    /// </summary>
    public string? ButtonLabel { get; init; }
}
