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
    /// A path in the user's home folder starts with <c language="text">~</c> instead, without regard to letter case and also when the home folder ends in a separator or is the whole path.
    /// </summary>
    [Theory]
    [InlineData("""C:\Users\Anna\Games\TF3\DATA""", """C:\Users\Anna\""", """~\Games\TF3\DATA""")]
    [InlineData("""c:\users\anna\DATA""", """C:\Users\Anna""", """~\DATA""")]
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
    /// The all-digit folder under <c language="text">userdata</c>, the Steam account, becomes <c language="text">&lt;steam-account&gt;</c>, at the end of a path and without regard to letter case.
    /// </summary>
    [Theory]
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
    public void ForLogKeepsWhatIsNoSteamAccount(string path)
        => Assert.Equal(path, PathUtils.ForLog(path, homeDirectory: null));

    /// <summary>
    /// A sibling folder with the same start, the directory itself and a path that leaves the directory with dots are not inside.
    /// </summary>
    [Theory]
    [InlineData("/games/Transport Fever 3 Decoy/TransportFever3", "/games/Transport Fever 3")]
    [InlineData("/games/Transport Fever 3", "/games/Transport Fever 3")]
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
