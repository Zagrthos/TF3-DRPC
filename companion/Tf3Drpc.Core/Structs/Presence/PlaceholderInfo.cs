using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Tf3Drpc.Core.Enums.Translation;

namespace Tf3Drpc.Core.Structs.Presence;

/// <summary>
/// A placeholder a template can use.
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct PlaceholderInfo : IEquatable<PlaceholderInfo>
{
    /// <summary>
    /// The placeholder as written in a template, with its braces.
    /// </summary>
    public string Name { get; init; }

    /// <summary>
    /// Tells whether the value is personal, such as money or the name of the save game.
    /// </summary>
    public bool IsPrivate { get; init; }

    /// <summary>
    /// The own text that explains the placeholder.
    /// </summary>
    public OwnText Description { get; init; }

    /// <inheritdoc/>
    public bool Equals(PlaceholderInfo other)
        => string.Equals(Name, other.Name, StringComparison.Ordinal) &&
            (IsPrivate == other.IsPrivate) &&
            (Description == other.Description);

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
        => (obj is PlaceholderInfo other) && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => HashCode.Combine(Name, IsPrivate, Description);

    /// <summary>
    /// Tells whether two values are equal.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    public static bool operator ==(in PlaceholderInfo left, in PlaceholderInfo right)
        => left.Equals(right);

    /// <summary>
    /// Tells whether two values differ.
    /// </summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    public static bool operator !=(in PlaceholderInfo left, in PlaceholderInfo right)
        => !left.Equals(right);
}
