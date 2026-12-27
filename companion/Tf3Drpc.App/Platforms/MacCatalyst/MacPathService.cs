using System;
using System.IO;
using System.Security;

using Foundation;

using Tf3Drpc.App.Constants;
using Tf3Drpc.App.Services.General;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Structs.General;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Finds the app's data folder and the game's files on macOS.
/// </summary>
internal sealed class MacPathService : PathServiceBase
{
    private const string BundleExtension = ".app";

    /// <summary>
    /// The take-over runs as the argument, so it is over before the base probes the data folder and before the file logger exists.
    /// </summary>
    public MacPathService()
        : this(DataFolderMover.Move(FindOldDataDirectory(), FindDataDirectory()))
    { }

    private MacPathService(in DataFolderMove move)
        : base(move.NewDirectory)
        => DataFolderMove = move;

    public override bool IsDataFolderInLibrary
        => true;

    public override DataFolderMove? DataFolderMove { get; }

    /// <summary>
    /// The app's folder in the Application Support folder of the user, as the system names it. It never depends on where the app is.
    /// </summary>
    /// <exception cref="InvalidOperationException">The bundle of the app has no identifier.</exception>
    private static string FindDataDirectory()
    {
        string[] support = NSSearchPath.GetDirectories(NSSearchPathDirectory.ApplicationSupportDirectory, NSSearchPathDomain.User);
        string bundleId = NSBundle.MainBundle.BundleIdentifier ?? throw new InvalidOperationException("The app has no bundle identifier.");

        return Path.Join(support[0], bundleId);
    }

    /// <summary>
    /// The DATA folder beside the .app bundle, where earlier versions kept their files. An app that macOS runs from a hidden copy finds none there.
    /// </summary>
    private static string FindOldDataDirectory()
    {
        string? directory = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (directory.EndsWith(BundleExtension, StringComparison.OrdinalIgnoreCase))
                return Path.Join(Path.GetDirectoryName(directory) ?? AppContext.BaseDirectory, AppConstants.DataFolderName);

            directory = Path.GetDirectoryName(directory);
        }

        return Path.Join(AppContext.BaseDirectory, AppConstants.DataFolderName);
    }

    protected override StringComparison PathComparison
        => StringComparison.Ordinal;

    protected override string? FindSteamDirectory()
    {
        try
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (string.IsNullOrWhiteSpace(profile))
                return null;

            string steam = Path.Join(profile, "Library", "Application Support", "Steam");

            return (Directory.Exists(steam)) ? steam : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
