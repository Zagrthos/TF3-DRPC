using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Utilities.General;

/// <summary>
/// Helpers for file system paths.
/// </summary>
internal static class PathUtils
{
    /// <summary>
    /// Shortens a path for the app log: the user's home folder becomes <c language="text">~</c>, and the digits folder under <c language="text">userdata</c>, the Steam account, becomes <c language="text">&lt;steam-account&gt;</c>.
    /// </summary>
    [return: NotNullIfNotNull(nameof(path))]
    public static string? ForLog(string? path)
        => ForLog(path, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>
    /// Shortens a path for the app log as <see cref="ForLog(string?)"/> does, with the home folder given by the caller. <see langword="null"/> stays <see langword="null"/>.
    /// </summary>
    [return: NotNullIfNotNull(nameof(path))]
    public static string? ForLog(string? path, string? homeDirectory)
    {
        if (string.IsNullOrEmpty(path))
            return path;

        return HideSteamAccount(HideHome(path, homeDirectory));
    }

    /// <summary>
    /// Returns whether a path lies below a directory, comparing the full paths with the given rule for letter case.
    /// </summary>
    public static bool IsInside(string path, string directory, StringComparison comparison)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        ArgumentException.ThrowIfNullOrEmpty(directory);

        string fullPath = Path.GetFullPath(path);
        string fullDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));

        if ((fullPath.Length <= fullDirectory.Length) || !fullPath.StartsWith(fullDirectory, comparison))
            return false;

        return IsSeparator(fullPath[fullDirectory.Length]);
    }

    private static string HideHome(string path, string? homeDirectory)
    {
        string home = (homeDirectory ?? string.Empty).TrimEnd('/', '\\');

        if ((home.Length is 0) || !path.StartsWith(home, StringComparison.OrdinalIgnoreCase))
            return path;

        if ((path.Length > home.Length) && !IsSeparator(path[home.Length]))
            return path;

        return PathConstants.HomeReplacement + path[home.Length..];
    }

    private static string HideSteamAccount(string path)
    {
        const string Folder = PathConstants.SteamUserDataFolderName;
        int from = 0;

        while (from < path.Length)
        {
            int index = path.IndexOf(Folder, from, StringComparison.OrdinalIgnoreCase);

            if (index is < 0)
                return path;

            int accountStart = index + Folder.Length + 1;
            from = index + Folder.Length;

            if (((index is > 0) && !IsSeparator(path[index - 1])) || (accountStart > path.Length) || !IsSeparator(path[from]))
                continue;

            int accountEnd = accountStart;

            while ((accountEnd < path.Length) && char.IsAsciiDigit(path[accountEnd]))
            {
                accountEnd++;
            }

            if ((accountEnd > accountStart) && ((accountEnd == path.Length) || IsSeparator(path[accountEnd])))
                return string.Concat(path.AsSpan(0, accountStart), PathConstants.SteamAccountReplacement, path.AsSpan(accountEnd));
        }

        return path;
    }

    private static bool IsSeparator(char character)
        => character is '/' or '\\';
}
