using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using System.Text;
using System.Threading;

using Tf3Drpc.App.Constants;
using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.General;
using Tf3Drpc.Core.Utilities.Game;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// What the path services of both platforms share: the data folder, its write probes and the game's files under Steam.
/// </summary>
internal abstract class PathServiceBase : IPathService
{
    private volatile bool _isDataWritable;
    private bool _logFileFailed;

    protected PathServiceBase(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        LogDirectory = Path.Join(DataDirectory, DataFolderConstants.LogFolderName);
        SettingsFilePath = Path.Join(DataDirectory, DataFolderConstants.SettingsFileName);
        _isDataWritable = ProbeDirectory(DataDirectory);
        IsLogDirectoryWritable = _isDataWritable && ProbeDirectory(LogDirectory);
        _logFileFailed = !IsLogDirectoryWritable;
    }

    public string DataDirectory { get; }
    public string LogDirectory { get; }
    public string SettingsFilePath { get; }

    public virtual bool IsDataFolderInLibrary
        => false;

    public virtual DataFolderMove? DataFolderMove
        => null;

    public bool IsDataWritable
        => _isDataWritable;

    public bool IsLogDirectoryWritable { get; }

    public bool IsLogFileAvailable
        => !Volatile.Read(ref _logFileFailed);

    public bool RefreshDataWritable()
    {
        _isDataWritable = ProbeDirectory(DataDirectory);

        return _isDataWritable;
    }

    public bool ReportLogFileFailure()
        => !Interlocked.Exchange(ref _logFileFailed, value: true);

    public GamePaths ResolveGamePaths(string? runningExecutablePath)
    {
        string? steam = FindSteamDirectory();
        string? userData = (steam is null) ? null : FindUserDataDirectory(steam, TimeProvider.System.GetUtcNow());
        string? logPath = (userData is null) ? null : Path.Join(userData, "crash_dump", "stdout.txt");
        string? profilePath = (userData is null) ? null : Path.Join(userData, "profile.lua");

        return new GamePaths() { LogPath = logPath, ProfilePath = profilePath, GameDirectory = FindGameDirectory(steam, runningExecutablePath) };
    }

    /// <summary>
    /// The Steam folder of the user, or <see langword="null"/> when it cannot be found.
    /// </summary>
    protected abstract string? FindSteamDirectory();

    /// <summary>
    /// How this platform compares paths: the rule for letter case.
    /// </summary>
    protected abstract StringComparison PathComparison { get; }

    /// <summary>
    /// The game folder comes from Steam's library list, never from the path of the process: the name of a process proves nothing about its folder. The running executable only chooses between several installed copies.
    /// </summary>
    private string? FindGameDirectory(string? steam, string? runningExecutablePath)
    {
        if (steam is null)
            return null;

        List<string> candidates = FindGameDirectories(steam);

        if (candidates.Count is 0)
            return null;

        if (runningExecutablePath is not null)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (IsInside(runningExecutablePath, candidates[i]))
                    return candidates[i];
            }
        }

        return candidates[0];
    }

    /// <summary>
    /// The game folders of the libraries in which Steam has installed the game: the manifest of the app and its folder both exist.
    /// </summary>
    private List<string> FindGameDirectories(string steam)
    {
        List<string> libraries = ReadLibraryPaths(steam);
        string? defaultLibrary = NormalizePath(steam);
        List<string> candidates = [];

        if (defaultLibrary is not null)
        {
            bool isListed = false;

            for (int i = 0; i < libraries.Count; i++)
            {
                isListed |= string.Equals(libraries[i], defaultLibrary, PathComparison);
            }

            if (!isListed)
                libraries.Add(defaultLibrary);
        }

        for (int i = 0; i < libraries.Count; i++)
        {
            string apps = Path.Join(libraries[i], AppConstants.SteamAppsFolderName);
            string manifest = Path.Join(apps, AppConstants.SteamAppManifestPrefix + AppConstants.GameSteamAppId + AppConstants.SteamAppManifestExtension);
            string game = Path.Join(apps, AppConstants.SteamCommonFolderName, AppConstants.GameFolderName);

            if (File.Exists(manifest) && Directory.Exists(game))
                candidates.Add(game);
        }

        return candidates;
    }

    /// <summary>
    /// The folders of Steam's library list as full paths. A file that is missing, too large or unreadable gives no library.
    /// </summary>
    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The file is small and local, and the loop of the monitor reads it on a thread of its own (2026-12-27).")]
    private static List<string> ReadLibraryPaths(string steam)
    {
        string file = Path.Join(steam, AppConstants.SteamAppsFolderName, AppConstants.SteamLibraryFoldersFileName);
        List<string> libraries = [];

        try
        {
            using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

            if (stream.Length is > AppConstants.MaxLibraryFoldersBytes)
                return libraries;

            using StreamReader reader = new(stream, Encoding.UTF8);
            IReadOnlyList<string> values = KeyValuesUtils.CollectValues(reader.ReadToEnd(), AppConstants.SteamLibraryPathKey);

            for (int i = 0; i < values.Count; i++)
            {
                string? library = NormalizePath(values[i]);

                if (library is not null)
                    libraries.Add(library);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        {
            libraries.Clear();
        }

        return libraries;
    }

    /// <summary>
    /// Only an absolute path counts: a relative one would depend on the working directory.
    /// </summary>
    private static string? NormalizePath(string path)
    {
        try
        {
            return (Path.IsPathFullyQualified(path)) ? Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)) : null;
        }
        catch (Exception exception) when (exception is IOException or SecurityException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    private bool IsInside(string path, string directory)
    {
        try
        {
            return PathUtils.IsInside(path, directory, PathComparison);
        }
        catch (Exception exception) when (exception is IOException or SecurityException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    private static string? FindUserDataDirectory(string steam, in DateTimeOffset now)
    {
        string root = Path.Join(steam, AppConstants.SteamUserDataFolderName);
        List<UserDataCandidate> candidates = [];

        try
        {
            foreach (string account in Directory.EnumerateDirectories(root))
            {
                string local = Path.Join(account, AppConstants.GameSteamAppId, "local");

                if (!Directory.Exists(local))
                    continue;

                string log = Path.Join(local, "crash_dump", "stdout.txt");
                DateTimeOffset? written = (File.Exists(log)) ? new DateTimeOffset(File.GetLastWriteTimeUtc(log)) : null;
                UserDataCandidate candidate = new() { Folder = local, LogWritten = written };
                candidates.Add(candidate);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }

        return UserDataUtils.ChooseFolder(candidates, in now);
    }

    private static bool ProbeDirectory(string directory)
    {
        string probe = Path.Join(directory, DataFolderConstants.WriteProbePrefix + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(probe, []);
            File.Delete(probe);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}
