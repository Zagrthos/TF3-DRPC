#nullable enable

using System;
using System.IO;

namespace SharedCode.Files;

/// <summary>
/// Compares folders by their full paths, with the rule for letter case that the caller gives.
/// </summary>
// Path.GetRelativePath compares with a rule for letter case that the system fixes, so it cannot serve here.
internal static class FolderPathUtils
{
    /// <summary>
    /// Whether two texts name the same folder, with or without a trailing separator. An empty text is the same only as an empty one.
    /// </summary>
    public static bool IsSameFolder(string first, string second, StringComparison comparison)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        return string.Equals(GetTrimmedFullPath(first), GetTrimmedFullPath(second), comparison);
    }

    /// <summary>
    /// Whether a path lies below a folder, which is <see langword="false"/> for the folder itself.
    /// </summary>
    public static bool IsInsideFolder(string path, string folder, StringComparison comparison)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentException.ThrowIfNullOrEmpty(folder);

        // With the trailing separator, a sibling folder whose name starts with the name of the folder cannot pass.
        string root = Path.GetFullPath(folder);
        if (!Path.EndsInDirectorySeparator(root))
            root += Path.DirectorySeparatorChar;

        string fullPath = GetTrimmedFullPath(path);

        // The root of a drive keeps its separator, so only the length tells that it is not below itself.
        return (fullPath.Length > root.Length) && fullPath.StartsWith(root, comparison);
    }

    private static string GetTrimmedFullPath(string path)
        => (path.Length is 0) ? path : Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
