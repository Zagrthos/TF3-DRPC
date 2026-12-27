using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using Tf3Drpc.Core.Enums.General;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Structs.General;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.General;

/// <summary>
/// Tests of <see cref="DataFolderMover"/> with an old and a new data folder in a temporary folder.
/// </summary>
public sealed class DataFolderMoverTests : IDisposable
{
    private const string Settings = "settings.json";
    private const string Mine = """{ "language": "de", "storeButton": false }""";
    private const string Log = "logs/TF3-DRPC_2026-12-01.log";
    private const string FinderFile = ".DS_Store";
    private const string SecondLog = "logs/TF3-DRPC_2026-12-011.log";
    private readonly string _root = Path.Join(Path.GetTempPath(), "tf3drpc-move-" + Guid.NewGuid().ToString("N"));
    private readonly string _oldFolder;
    private readonly string _newFolder;

    /// <summary>
    /// Creates a unique temporary folder, below which the old and the new data folder of a test stand.
    /// </summary>
    public DataFolderMoverTests()
    {
        _oldFolder = Path.Join(_root, "app", "DATA");
        _newFolder = Path.Join(_root, "library", "companion");
        Directory.CreateDirectory(_root);
    }

    /// <summary>
    /// Deletes the temporary folder and every file in it.
    /// </summary>
    public void Dispose()
        => Directory.Delete(_root, recursive: true);

    /// <summary>
    /// Without an old folder nothing happens, and the new folder is not created.
    /// </summary>
    [Fact]
    public void NothingHappensWithoutAnOldFolder()
    {
        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.NothingToDo, move.Result);
        Assert.Equal(_oldFolder, move.OldDirectory);
        Assert.Equal(_newFolder, move.NewDirectory);
        Assert.False(Directory.Exists(_newFolder));
    }

    /// <summary>
    /// A folder that is both the old and the new one, also when written with another case of letters, keeps its files.
    /// </summary>
    [Fact]
    public void NothingHappensWhenBothFoldersAreTheSame()
    {
        Write(_oldFolder, Settings, Mine);

        DataFolderMove move = DataFolderMover.Move(_oldFolder, Path.Join(_root, "app", "data") + Path.DirectorySeparatorChar);

        Assert.Equal(DataFolderMoveResult.NothingToDo, move.Result);
        Assert.Equal(Mine, Read(_oldFolder, Settings));
    }

    /// <summary>
    /// The settings and the logs move to the new folder, and the old folder is deleted.
    /// </summary>
    [Fact]
    public void SettingsAndLogsAreTakenOver()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        Write(_oldFolder, SecondLog, "second");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal(Mine, Read(_newFolder, Settings));
        Assert.Equal("first", Read(_newFolder, Log));
        Assert.Equal("second", Read(_newFolder, SecondLog));
        Assert.Equal(3, Directory.GetFiles(_newFolder, "*", SearchOption.AllDirectories).Length);
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// A copied log keeps the time of its last writing, by which the clean-up deletes old logs.
    /// </summary>
    [Fact]
    public void ALogKeepsTheTimeOfItsLastWriting()
    {
        Write(_oldFolder, Log, "first");
        DateTime written = new(2026, 12, 1, 8, 30, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(Path.Join(_oldFolder, Log), written);

        DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(written, File.GetLastWriteTimeUtc(Path.Join(_newFolder, Log)));
    }

    /// <summary>
    /// The temporary settings file and the probes of the write test are deleted with the folder and not copied.
    /// </summary>
    [Fact]
    public void LeftoversOfTheAppAreDeletedAndNotCopied()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Settings + ".tmp", "half");
        Write(_oldFolder, ".write-test-0123", string.Empty);
        Write(_oldFolder, "logs/.write-test-4567", string.Empty);

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Single(Directory.GetFiles(_newFolder, "*", SearchOption.AllDirectories));
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// A file that the app did not write stays where it is, and so does the folder that holds it.
    /// </summary>
    [Theory]
    [InlineData("notes.txt")]
    [InlineData("logs/other.log")]
    [InlineData("logs/TF3-DRPC_copy.log")]
    [InlineData("logs/more/TF3-DRPC_2026-12-01.log")]
    [InlineData("backup/settings.json")]
    public void AForeignFileStaysWithItsFolder(string foreign)
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, foreign, "theirs");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal("theirs", Read(_oldFolder, foreign));
        Assert.False(File.Exists(Path.Join(_oldFolder, Settings)));
        Assert.False(File.Exists(Path.Join(_newFolder, foreign)));
    }

    /// <summary>
    /// After an interruption between copying and deleting, the files that are already there with the same content count as copied.
    /// </summary>
    [Fact]
    public void FilesThatAreAlreadyThereWithTheSameContentCountAsCopied()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        Write(_newFolder, Settings, Mine);
        Write(_newFolder, Log, "first");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal("first", Read(_newFolder, Log));
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// A temporary file that an interrupted copy left behind is replaced, and the take-over ends.
    /// </summary>
    [Fact]
    public void AnInterruptedCopyIsFinished()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        Write(_newFolder, Settings, Mine);
        Write(_newFolder, Settings + ".moving", "mi");
        Write(_newFolder, Log + ".moving", "fir");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal("first", Read(_newFolder, Log));
        Assert.Equal(2, Directory.GetFiles(_newFolder, "*", SearchOption.AllDirectories).Length);
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// Other settings in the new folder win, and the old folder stays completely.
    /// </summary>
    [Fact]
    public void OtherSettingsInTheNewFolderKeepTheOldFolder()
    {
        Write(_oldFolder, Settings, "old");
        Write(_oldFolder, Log, "first");
        Write(_newFolder, Settings, "new");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Kept, move.Result);
        Assert.Equal("new", Read(_newFolder, Settings));
        Assert.Equal("old", Read(_oldFolder, Settings));
        Assert.Equal("first", Read(_oldFolder, Log));
    }

    /// <summary>
    /// A log of the same name with other content keeps the old folder, the settings included.
    /// </summary>
    [Fact]
    public void AnotherLogOfTheSameNameKeepsTheOldFolder()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        Write(_newFolder, Log, "other");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Kept, move.Result);
        Assert.Equal("other", Read(_newFolder, Log));
        Assert.Equal("first", Read(_oldFolder, Log));
        Assert.Equal(Mine, Read(_oldFolder, Settings));
    }

    /// <summary>
    /// A file that cannot be read keeps every old file, and leaves no temporary file.
    /// </summary>
    [Fact]
    public void ALockedOldFileKeepsEverything()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows enforces FileShare.");
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        using FileStream held = new(Path.Join(_oldFolder, Log), FileMode.Open, FileAccess.Read, FileShare.None);

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.True(File.Exists(Path.Join(_oldFolder, Settings)));
        Assert.True(File.Exists(Path.Join(_oldFolder, Log)));
        Assert.Single(Directory.GetFiles(_newFolder, "*", SearchOption.AllDirectories));
    }

    /// <summary>
    /// A file that cannot be deleted stays, and the next take-over deletes it.
    /// </summary>
    [Fact]
    public void AFailedDeletionIsTriedAgain()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows enforces FileShare.");
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        DataFolderMoveResult first = MoveWhileHeld(Log);
        bool stayed = File.Exists(Path.Join(_oldFolder, Log));

        DataFolderMove second = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, first);
        Assert.True(stayed);
        Assert.Equal(DataFolderMoveResult.TakenOver, second.Result);
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// A new folder that cannot be created keeps every old file.
    /// </summary>
    [Fact]
    public void ANewFolderThatCannotBeCreatedKeepsEverything()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_root, "blocker", "a file, not a folder");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, Path.Join(_root, "blocker", "companion"));

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.Equal(Mine, Read(_oldFolder, Settings));
    }

    /// <summary>
    /// A second take-over finds nothing to do, also when a foreign file kept the old folder.
    /// </summary>
    [Fact]
    public void ASecondTakeOverDoesNothing()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, "notes.txt", "theirs");
        DataFolderMover.Move(_oldFolder, _newFolder);

        DataFolderMove second = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.NothingToDo, second.Result);
        Assert.Equal(Mine, Read(_newFolder, Settings));
        Assert.Equal("theirs", Read(_oldFolder, "notes.txt"));
    }

    /// <summary>
    /// A folder that nothing proves to be the app's stays with all it holds, also with settings of another program.
    /// </summary>
    [Theory]
    [InlineData("""{ "language": "de", "preset": "loud" }""")]
    [InlineData("""["language", "storeButton"]""")]
    [InlineData("not JSON")]
    [InlineData("")]
    public void AFolderOfAnotherProgramIsNotTouched(string settings)
    {
        Write(_oldFolder, Settings, settings);
        Write(_oldFolder, Settings + ".tmp", "theirs");
        Directory.CreateDirectory(Path.Join(_oldFolder, "logs"));

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.NothingToDo, move.Result);
        Assert.Equal(settings, Read(_oldFolder, Settings));
        Assert.Equal("theirs", Read(_oldFolder, Settings + ".tmp"));
        Assert.True(Directory.Exists(Path.Join(_oldFolder, "logs")));
        Assert.False(Directory.Exists(_newFolder));
    }

    /// <summary>
    /// An empty folder of the same name stays, because nothing shows that the app made it.
    /// </summary>
    [Fact]
    public void AnEmptyFolderStays()
    {
        Directory.CreateDirectory(Path.Join(_oldFolder, "logs"));

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.NothingToDo, move.Result);
        Assert.True(Directory.Exists(Path.Join(_oldFolder, "logs")));
    }

    /// <summary>
    /// A daily log proves the folder, so settings that a player broke by hand are taken over too.
    /// </summary>
    [Fact]
    public void ALogProvesTheFolder()
    {
        Write(_oldFolder, Settings, "broken");
        Write(_oldFolder, Log, "first");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal("broken", Read(_newFolder, Settings));
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// The file that Finder leaves in a folder does not keep the old folders, and is not copied.
    /// </summary>
    [Fact]
    public void TheFileOfFinderDoesNotKeepTheFolder()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, Log, "first");
        Write(_oldFolder, FinderFile, "view");
        Write(_oldFolder, "logs/" + FinderFile, "view");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.TakenOver, move.Result);
        Assert.Equal(2, Directory.GetFiles(_newFolder, "*", SearchOption.AllDirectories).Length);
        Assert.False(Directory.Exists(_oldFolder));
    }

    /// <summary>
    /// The file of Finder stays in a folder that stays for another file.
    /// </summary>
    [Fact]
    public void TheFileOfFinderStaysBesideAForeignFile()
    {
        Write(_oldFolder, Settings, Mine);
        Write(_oldFolder, FinderFile, "view");
        Write(_oldFolder, "notes.txt", "theirs");

        DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal("view", Read(_oldFolder, FinderFile));
        Assert.Equal("theirs", Read(_oldFolder, "notes.txt"));
    }

    /// <summary>
    /// A player may keep the new folder behind a link. Without an old folder that is no failure.
    /// </summary>
    [Fact]
    public void ALinkedNewFolderIsNoFailureWithoutAnOldFolder()
    {
        string elsewhere = Path.Join(_root, "elsewhere");
        Directory.CreateDirectory(elsewhere);
        Assert.SkipUnless(TryLinkFolder(_newFolder, elsewhere), "No symbolic link can be created here.");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.NothingToDo, move.Result);
    }

    /// <summary>
    /// A link in the place of a file of the app is not followed, so nothing is deleted.
    /// </summary>
    [Theory]
    [InlineData(Settings)]
    [InlineData(Log)]
    public void ALinkedOldFileIsNotTakenOver(string name)
    {
        Write(_oldFolder, "notes.txt", "theirs");
        Write(_root, "elsewhere", "linked");
        Assert.SkipUnless(TryLinkFile(Path.Join(_oldFolder, name), Path.Join(_root, "elsewhere")), "No symbolic link can be created here.");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.False(File.Exists(Path.Join(_newFolder, name)));
        Assert.Equal("linked", Read(_oldFolder, name));
        Assert.Equal("linked", Read(_root, "elsewhere"));
    }

    /// <summary>
    /// A linked old folder or log folder is left alone with everything behind the link.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("logs")]
    public void ALinkedOldFolderIsNotFollowed(string name)
    {
        string elsewhere = Path.Join(_root, "elsewhere");
        Write(elsewhere, "TF3-DRPC_2026-12-01.log", "linked");
        Assert.SkipUnless(TryLinkFolder(Path.Join(_oldFolder, name), elsewhere), "No symbolic link can be created here.");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.Equal("linked", Read(elsewhere, "TF3-DRPC_2026-12-01.log"));
        Assert.False(File.Exists(Path.Join(_newFolder, Log)));
    }

    /// <summary>
    /// A new folder that is a link to the old one does not make the take-over delete the only copy.
    /// </summary>
    [Fact]
    public void ANewFolderThatLinksToTheOldOneKeepsTheFiles()
    {
        Write(_oldFolder, Settings, Mine);
        Assert.SkipUnless(TryLinkFolder(_newFolder, _oldFolder), "No symbolic link can be created here.");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.Equal(Mine, Read(_oldFolder, Settings));
    }

    /// <summary>
    /// A new file that is a link to the old one does not count as copied.
    /// </summary>
    [Fact]
    public void ANewFileThatLinksToTheOldOneKeepsTheFile()
    {
        Write(_oldFolder, Settings, Mine);
        Assert.SkipUnless(TryLinkFile(Path.Join(_newFolder, Settings), Path.Join(_oldFolder, Settings)), "No symbolic link can be created here.");

        DataFolderMove move = DataFolderMover.Move(_oldFolder, _newFolder);

        Assert.Equal(DataFolderMoveResult.Failed, move.Result);
        Assert.Equal(Mine, Read(_oldFolder, Settings));
    }

    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "A helper of synchronous tests with tiny files (2026-12-27).")]
    private static void Write(string folder, string name, string content)
    {
        string path = Path.Join(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "A helper of synchronous tests with tiny files (2026-12-27).")]
    private static string Read(string folder, string name)
        => File.ReadAllText(Path.Join(folder, name));

    private static bool TryLinkFile(string path, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            File.CreateSymbolicLink(path, target);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool TryLinkFolder(string path, string target)
    {
        string link = Path.TrimEndingDirectorySeparator(path);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);

        try
        {
            Directory.CreateSymbolicLink(link, target);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "A helper of synchronous tests with tiny files (2026-12-27).")]
    private DataFolderMoveResult MoveWhileHeld(string name)
    {
        // Others may read the file and may not delete it.
        using FileStream held = new(Path.Join(_oldFolder, name), FileMode.Open, FileAccess.Read, FileShare.Read);

        return DataFolderMover.Move(_oldFolder, _newFolder).Result;
    }
}
