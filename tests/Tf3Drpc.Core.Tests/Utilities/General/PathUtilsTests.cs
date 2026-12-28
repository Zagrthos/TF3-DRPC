using System;

using Tf3Drpc.Core.Utilities.General;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.General;

/// <summary>
/// Tests of <see cref="PathUtils"/>, which shortens paths for the app log and checks whether a path lies in a folder.
/// </summary>
public sealed class PathUtilsTests
{
    /// <summary>
    /// A path in the user's home folder starts with <c language="text">~</c> instead, with Windows and Unix separators alike and whether or not the home folder ends in a separator.
    /// </summary>
    [Theory]
    [InlineData("""C:\Users\Anna\Games\TF3\DATA""", """C:\Users\Anna""", """~\Games\TF3\DATA""")]
    [InlineData("""C:\Users\Anna\Games\TF3\DATA""", """C:\Users\Anna\""", """~\Games\TF3\DATA""")]
    [InlineData("""c:\users\anna\DATA""", """C:\Users\Anna""", """~\DATA""")]
    [InlineData("/Users/anna/Library/Application Support/Steam", "/Users/anna", "~/Library/Application Support/Steam")]
    [InlineData("/Users/anna", "/Users/anna", "~")]
    public void ForLogReplacesTheHomeFolder(string path, string home, string expected)
        => Assert.Equal(expected, PathUtils.ForLog(path, home));

    /// <summary>
    /// A folder that only starts with the same letters as the home folder, such as "/Users/annabel", is not in it and stays as it is.
    /// </summary>
    [Fact]
    public void ForLogKeepsAFolderBesideTheHomeFolder()
        => Assert.Equal("/Users/annabel/DATA", PathUtils.ForLog("/Users/annabel/DATA", "/Users/anna"));

    /// <summary>
    /// A missing or empty home folder replaces nothing.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    public void ForLogWithoutAHomeFolderKeepsThePath(string? home)
        => Assert.Equal("/Users/anna/DATA", PathUtils.ForLog("/Users/anna/DATA", home));

    /// <summary>
    /// The all-digit folder under <c language="text">userdata</c>, the Steam account, becomes <c language="text">&lt;steam-account&gt;</c>, in Windows and Unix paths.
    /// </summary>
    [Theory]
    [InlineData("""C:\Program Files (x86)\Steam\userdata\123456789\3493540\local\crash_dump\stdout.txt""", """C:\Program Files (x86)\Steam\userdata\<steam-account>\3493540\local\crash_dump\stdout.txt""")]
    [InlineData("/Volumes/Games/Steam/userdata/123456789/3493540/local", "/Volumes/Games/Steam/userdata/<steam-account>/3493540/local")]
    [InlineData("/Steam/userdata/123456789", "/Steam/userdata/<steam-account>")]
    [InlineData("/Steam/UserData/123456789/x", "/Steam/UserData/<steam-account>/x")]
    public void ForLogReplacesTheSteamAccount(string path, string expected)
        => Assert.Equal(expected, PathUtils.ForLog(path, homeDirectory: null));

    /// <summary>
    /// A folder under <c language="text">userdata</c> that is not all digits, a <c language="text">userdata</c> folder that only ends a longer name, and a path that ends in <c language="text">userdata</c> stay as they are.
    /// </summary>
    [Theory]
    [InlineData("/Steam/userdata/12ab34/x")]
    [InlineData("/Steam/userdata//x")]
    [InlineData("/Steam/myuserdata/123456789/x")]
    [InlineData("/Steam/userdata")]
    [InlineData("/Steam/userdata/")]
    public void ForLogKeepsWhatIsNoSteamAccount(string path)
        => Assert.Equal(path, PathUtils.ForLog(path, homeDirectory: null));

    /// <summary>
    /// The home folder and the Steam account are both replaced in one path.
    /// </summary>
    [Fact]
    public void ForLogReplacesBothInOnePath()
        => Assert.Equal
        (
            "~/Library/Application Support/Steam/userdata/<steam-account>/3493540/local/crash_dump/stdout.txt",
            PathUtils.ForLog("/Users/anna/Library/Application Support/Steam/userdata/123456789/3493540/local/crash_dump/stdout.txt", "/Users/anna")
        );

    /// <summary>
    /// A missing path stays <see langword="null"/> and an empty one stays empty.
    /// </summary>
    [Fact]
    public void ForLogKeepsNullAndEmpty()
    {
        Assert.Null(PathUtils.ForLog(path: null, "/Users/anna"));
        Assert.Equal(string.Empty, PathUtils.ForLog(string.Empty, "/Users/anna"));
    }

    /// <summary>
    /// The short overload uses the home folder of the current user.
    /// </summary>
    [Fact]
    public void ForLogUsesTheCurrentUsersHomeFolderByDefault()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Assert.Equal(PathUtils.ForLog(home + "/DATA", home), PathUtils.ForLog(home + "/DATA"));
    }

    /// <summary>
    /// A path below a directory is inside it, also when the directory ends in a separator.
    /// </summary>
    [Theory]
    [InlineData("/games/Transport Fever 3/TransportFever3", "/games/Transport Fever 3")]
    [InlineData("/games/Transport Fever 3/TransportFever3", "/games/Transport Fever 3/")]
    [InlineData("/games/Transport Fever 3/bin/../TransportFever3", "/games/Transport Fever 3")]
    public void IsInsideFindsAPathBelowTheDirectory(string path, string directory)
        => Assert.True(PathUtils.IsInside(path, directory, StringComparison.Ordinal));

    /// <summary>
    /// A sibling folder with the same start, the directory itself, a parent folder and a path that leaves the directory with dots are not inside.
    /// </summary>
    [Theory]
    [InlineData("/games/Transport Fever 3 Decoy/TransportFever3", "/games/Transport Fever 3")]
    [InlineData("/games/Transport Fever 3", "/games/Transport Fever 3")]
    [InlineData("/games", "/games/Transport Fever 3")]
    [InlineData("/games/Transport Fever 3/../Decoy/TransportFever3", "/games/Transport Fever 3")]
    public void IsInsideRefusesWhatLiesOutside(string path, string directory)
        => Assert.False(PathUtils.IsInside(path, directory, StringComparison.Ordinal));

    /// <summary>
    /// The letter case counts only with the ordinal rule.
    /// </summary>
    [Fact]
    public void IsInsideFollowsTheCaseRule()
    {
        Assert.False(PathUtils.IsInside("/GAMES/tf3/TransportFever3", "/games/TF3", StringComparison.Ordinal));
        Assert.True(PathUtils.IsInside("/GAMES/tf3/TransportFever3", "/games/TF3", StringComparison.OrdinalIgnoreCase));
    }
}
