using System;
using System.IO;
using System.Security;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Deletes old daily log files. Other files in the folder are left alone.
/// </summary>
internal static class LogFileCleaner
{
    /// <summary>
    /// Deletes the daily logs of the app in <paramref name="logDirectory"/> that are older than the retention time.
    /// </summary>
    public static void DeleteOldFiles(string logDirectory, in DateTimeOffset now)
    {
        try
        {
            if (!Directory.Exists(logDirectory))
                return;

            DateTimeOffset limit = now.AddDays(-AppConstants.LogRetentionDays);

            string[] files = Directory.GetFiles(logDirectory);

            for (int i = 0; i < files.Length; i++)
            {
                if (LogFileUtils.IsDailyLog(Path.GetFileName(files[i])))
                    DeleteIfOlder(files[i], in limit);
            }
        }
        catch (Exception exception) when (IsExpectedFailure(exception))
        {
            // Cleaning up is best effort. The next start tries again.
        }
    }

    private static void DeleteIfOlder(string file, in DateTimeOffset limit)
    {
        try
        {
            DateTimeOffset written = new(File.GetLastWriteTimeUtc(file));

            if (written >= limit)
                return;

            File.Delete(file);
        }
        catch (Exception exception) when (IsExpectedFailure(exception))
        {
            // A locked file stays. The other old files are still cleaned up.
        }
    }

    private static bool IsExpectedFailure(Exception exception)
        => exception is IOException or UnauthorizedAccessException or SecurityException;
}
