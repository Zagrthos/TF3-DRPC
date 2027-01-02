#nullable enable

using System;
using System.IO;
using System.IO.Compression;

namespace SharedCode.Files;

/// <summary>
/// Answers the two questions about an archive entry that stand before it is unpacked. Refusing it is the task of the caller.
/// </summary>
internal static class ArchiveEntryUtils
{
    /// <summary>
    /// Gives the full path of an entry below <paramref name="root"/>, or <see langword="false"/> and an empty path for an entry that leaves that folder.
    /// </summary>
    public static bool TryGetPathInside(string root, string entryName, out string fullPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(root);
        ArgumentNullException.ThrowIfNull(entryName);

        // An empty entry name gives the base path itself, so the base ends in a separator like every folder entry.
        string folder = Path.GetFullPath(root);
        if (!Path.EndsInDirectorySeparator(folder))
            folder += Path.DirectorySeparatorChar;

        // Ordinal alone would refuse harmless entries on Windows: for a name with a "~", the full path can spell the folder as the disk does and not as the caller did.
        // Elsewhere a folder whose name differs only in case can be another folder.
        StringComparison comparison = (OperatingSystem.IsWindows())
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        // A rooted entry name wins over the folder, so that the comparison with the folder refuses it.
        string target = Path.GetFullPath(entryName, folder);

        // A name such as "./" is the entry of the folder itself, which unpacking may meet and which leaves nothing outside.
        bool inside = FolderPathUtils.IsInsideFolder(target, folder, comparison)
            || (Path.EndsInDirectorySeparator(target) && FolderPathUtils.IsSameFolder(target, folder, comparison));
        fullPath = (inside) ? target : string.Empty;

        return inside;
    }

    /// <summary>
    /// Whether the entry is encrypted.
    /// </summary>
    public static bool IsEncrypted(ZipArchiveEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return entry.EncryptionMethod is not ZipEncryptionMethod.None;
    }
}
