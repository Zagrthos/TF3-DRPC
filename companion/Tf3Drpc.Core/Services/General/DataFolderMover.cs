using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.General;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Structs.General;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Takes over the data folder that an earlier version kept beside the app. No old file is deleted before every one of them is in the new folder.
/// </summary>
internal static class DataFolderMover
{
    private const string CopySuffix = ".moving";

    #region Take-over

    /// <summary>
    /// Moves the files that the app wrote from <paramref name="oldDirectory"/> to <paramref name="newDirectory"/>. A file error ends in the result and is not thrown.
    /// </summary>
    public static DataFolderMove Move(string oldDirectory, string newDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(oldDirectory);
        ArgumentException.ThrowIfNullOrEmpty(newDirectory);

        DataFolderMoveResult result;

        try
        {
            result = MoveFiles(oldDirectory, newDirectory);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            result = DataFolderMoveResult.Failed;
        }

        return new DataFolderMove() { OldDirectory = oldDirectory, NewDirectory = newDirectory, Result = result };
    }

    private static DataFolderMoveResult MoveFiles(string oldDirectory, string newDirectory)
    {
        if (IsSameFolder(oldDirectory, newDirectory))
            return DataFolderMoveResult.NothingToDo;

        DirectoryInfo oldFolder = new(oldDirectory);

        // A link is never followed. It could also make the two folders one, and a delete would then take the only copy.
        if (IsLink(oldFolder))
            return DataFolderMoveResult.Failed;

        if (!oldFolder.Exists)
            return DataFolderMoveResult.NothingToDo;

        if (IsLink(new DirectoryInfo(newDirectory)))
            return DataFolderMoveResult.Failed;

        List<string> files = [];
        List<string> leftovers = [];
        bool isComplete = FindOwnFiles(oldFolder, files, leftovers);

        // Another program or the user can have a folder of this name there too, also with a settings.json in it.
        if (!IsFolderOfTheApp(oldDirectory, files))
            return (isComplete) ? DataFolderMoveResult.NothingToDo : DataFolderMoveResult.Failed;

        for (int i = 0; i < files.Count; i++)
        {
            DataFolderMoveResult copied = Copy(Path.Join(oldDirectory, files[i]), Path.Join(newDirectory, files[i]));

            if (copied is not DataFolderMoveResult.TakenOver)
                return copied;
        }

        if (!isComplete)
            return DataFolderMoveResult.Failed;

        // The files come last, because the next start knows the folder by them when this one is interrupted.
        Delete(oldDirectory, leftovers);
        Delete(oldDirectory, files);
        RemoveIfEmpty(Path.Join(oldDirectory, DataFolderConstants.LogFolderName));
        RemoveIfEmpty(oldDirectory);

        return DataFolderMoveResult.TakenOver;
    }

    #endregion Take-over

    #region Finding the files

    /// <summary>
    /// Returns whether the app wrote the folder: it holds a daily log, whose name carries the name of the app, or settings with the keys of the app.
    /// </summary>
    private static bool IsFolderOfTheApp(string directory, List<string> files)
    {
        for (int i = 0; i < files.Count; i++)
        {
            if (!string.Equals(files[i], DataFolderConstants.SettingsFileName, StringComparison.Ordinal) || SettingsStore.IsSettingsFile(Path.Join(directory, files[i])))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Collects the paths of the app's own files relative to the folder, the settings first. Returns false when a link stands where such a file or the log folder belongs.
    /// </summary>
    private static bool FindOwnFiles(DirectoryInfo folder, List<string> files, List<string> leftovers)
    {
        bool isComplete = true;
        FileSystemInfo[] entries = folder.GetFileSystemInfos();

        for (int i = 0; i < entries.Length; i++)
        {
            string name = entries[i].Name;

            if (string.Equals(name, DataFolderConstants.LogFolderName, StringComparison.Ordinal))
            {
                isComplete &= FindLogFiles(entries[i], files, leftovers);
                continue;
            }

            bool isSettings = string.Equals(name, DataFolderConstants.SettingsFileName, StringComparison.Ordinal);
            bool isLeftover = string.Equals(name, DataFolderConstants.SettingsFileName + SettingsConstants.TemporaryExtension, StringComparison.Ordinal)
                || name.StartsWith(DataFolderConstants.WriteProbePrefix, StringComparison.Ordinal);

            if (!isSettings && !isLeftover)
                continue;

            if (IsLink(entries[i]))
            {
                isComplete = false;
            }
            else if (entries[i] is FileInfo)
            {
                if (isSettings)
                {
                    files.Insert(0, name);
                }
                else
                {
                    leftovers.Add(name);
                }
            }
        }

        return isComplete;
    }

    private static bool FindLogFiles(FileSystemInfo logFolder, List<string> files, List<string> leftovers)
    {
        if (IsLink(logFolder))
            return false;

        if (logFolder is not DirectoryInfo folder)
            return true;

        bool isComplete = true;
        FileSystemInfo[] entries = folder.GetFileSystemInfos();

        for (int i = 0; i < entries.Length; i++)
        {
            string name = entries[i].Name;
            bool isLog = LogFileUtils.IsDailyLog(name);

            if (!isLog && !name.StartsWith(DataFolderConstants.WriteProbePrefix, StringComparison.Ordinal))
                continue;

            if (IsLink(entries[i]))
            {
                isComplete = false;
            }
            else if (entries[i] is FileInfo)
            {
                List<string> target = (isLog) ? files : leftovers;
                target.Add(Path.Join(DataFolderConstants.LogFolderName, name));
            }
        }

        return isComplete;
    }

    #endregion Finding the files

    #region Copying and deleting

    /// <summary>
    /// Copies one file through a temporary one, reads it back and only then gives it its name. A file that already has the name is never overwritten.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The files are small and local, and the take-over has to end before the app uses its data folder (2026-12-27).")]
    private static DataFolderMoveResult Copy(string source, string target)
    {
        string folder = Path.GetDirectoryName(target) ?? target;

        if (IsLink(new DirectoryInfo(folder)) || IsLink(new FileInfo(target)))
            return DataFolderMoveResult.Failed;

        Directory.CreateDirectory(folder);
        string temporary = target + CopySuffix;

        // An interrupted copy may have left it behind.
        File.Delete(temporary);
        byte[] content = File.ReadAllBytes(source);

        if (File.Exists(target))
            return (HasContent(target, content)) ? DataFolderMoveResult.TakenOver : DataFolderMoveResult.Kept;

        try
        {
            using (FileStream stream = new(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(content);

                // The old file is deleted later, so the copy has to be on the disk and not only on its way there.
                stream.Flush(flushToDisk: true);
            }

            // The clean-up of old logs goes by this time.
            File.SetLastWriteTimeUtc(temporary, File.GetLastWriteTimeUtc(source));

            if (!HasContent(temporary, content))
                return DataFolderMoveResult.Failed;

            File.Move(temporary, target, overwrite: false);

            return DataFolderMoveResult.TakenOver;
        }
        finally
        {
            TryDelete(temporary);
        }
    }

    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The files are small and local, and the take-over has to end before the app uses its data folder (2026-12-27).")]
    private static bool HasContent(string path, byte[] content)
        => File.ReadAllBytes(path).AsSpan().SequenceEqual(content);

    private static void Delete(string directory, List<string> files)
    {
        for (int i = 0; i < files.Count; i++)
        {
            File.Delete(Path.Join(directory, files[i]));
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            // The next start deletes it before it copies.
        }
    }

    /// <summary>
    /// Deletes the folder when it holds nothing, or only the file that Finder leaves in a folder that it has shown.
    /// </summary>
    private static void RemoveIfEmpty(string directory)
    {
        try
        {
            DirectoryInfo folder = new(directory);

            if (IsLink(folder))
                return;

            if (folder.GetFileSystemInfos() is [FileInfo { Name: DataFolderConstants.FinderFileName } finderFile])
                finderFile.Delete();

            folder.Delete();
        }
        catch (Exception exception) when (IsExpected(exception))
        {
            // A folder that holds something stays, and so does one that is not there.
        }
    }

    #endregion Copying and deleting

    #region Checks

    /// <summary>
    /// The Mac does not tell the case of letters apart, and taking two folders for one only does nothing.
    /// </summary>
    private static bool IsSameFolder(string first, string second)
        => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)), StringComparison.OrdinalIgnoreCase);

    private static bool IsLink(FileSystemInfo entry)
        => entry.LinkTarget is not null;

    private static bool IsExpected(Exception exception)
        => exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException;

    #endregion Checks
}
