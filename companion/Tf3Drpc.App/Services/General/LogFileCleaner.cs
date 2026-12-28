using System;
using System.IO;
using System.Security;

using Tf3Drpc.App.Constants;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Deletes old daily log files. Other files in the folder are left alone.
/// </summary>
internal static class LogFileCleaner
{
    /// <summary>
    /// Deletes <c language="text">TF3-DRPC_*.log</c> files older than the retention time in <paramref name="logDirectory"/>.
    /// </summary>
    public static void DeleteOldFiles(string logDirectory, in DateTimeOffset now)
    {
        try
        {
            if (!Directory.Exists(logDirectory))
                return;

            const string Pattern = AppConstants.LogFilePrefix + "*" + AppConstants.LogFileExtension;
            DateTimeOffset limit = now.AddDays(-AppConstants.LogRetentionDays);

            string[] files = Directory.GetFiles(logDirectory, Pattern);

            for (int i = 0; i < files.Length; i++)
            {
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
