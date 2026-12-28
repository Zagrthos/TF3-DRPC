using System;
using System.Globalization;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Utilities.General;

/// <summary>
/// Helpers for the daily log files.
/// </summary>
internal static class LogFileUtils
{
    /// <summary>
    /// Returns whether a file name is that of a daily log of the app: the date, and a number for a further file of the same day.
    /// </summary>
    public static bool IsDailyLog(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        if (!fileName.StartsWith(DataFolderConstants.LogFilePrefix, StringComparison.Ordinal) || !fileName.EndsWith(DataFolderConstants.LogFileExtension, StringComparison.Ordinal))
            return false;

        ReadOnlySpan<char> middle = fileName.AsSpan()[DataFolderConstants.LogFilePrefix.Length..^DataFolderConstants.LogFileExtension.Length];
        int dateLength = DataFolderConstants.LogFileDateFormat.Length;

        return (middle.Length >= dateLength)
            && DateOnly.TryParseExact(middle[..dateLength], DataFolderConstants.LogFileDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            && !middle[dateLength..].ContainsAnyExceptInRange('0', '9');
    }
}
