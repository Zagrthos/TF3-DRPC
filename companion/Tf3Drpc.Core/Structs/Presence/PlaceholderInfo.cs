using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.Translation;

namespace Tf3Drpc.Core.Structs.Presence;

/// <summary>
/// A placeholder a template can use.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct PlaceholderInfo
{
    /// <summary>
    /// The placeholder as written in a template, with its braces.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Tells whether the value is personal, such as money or the name of the save game.
    /// </summary>
    public bool IsPrivate { get; init; }

    /// <summary>
    /// The own text that explains the placeholder.
    /// </summary>
    public OwnText Description { get; init; }
}
