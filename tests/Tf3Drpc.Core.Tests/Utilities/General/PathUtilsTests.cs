using System;

using Tf3Drpc.Core.Utilities.General;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.General;

/// <summary>
/// Tests of <see cref="PathUtils"/>, which shortens paths for the app log.
/// </summary>
public sealed class PathUtilsTests
{
    /// <summary>
    /// The home folder becomes <c language="text">~</c> also where it does not start the text, such as behind the prefix of a long path.
    /// </summary>
    [Fact]
    public void ForLogReplacesTheHomeFolderWhereverItStands()
        => Assert.Equal("""\\?\~\DATA""", PathUtils.ForLog("""\\?\C:\Users\Anna\DATA""", """C:\Users\Anna"""));

    /// <summary>
    /// The all-digit folder under <c language="text">userdata</c>, the Steam account, becomes <c language="text">&lt;steam-account&gt;</c>, in a Windows path, at the end of a path and without regard to letter case.
    /// </summary>
    [Theory]
    [InlineData("""C:\Program Files (x86)\Steam\userdata\123456789\3493540\local\crash_dump\stdout.txt""", """C:\Program Files (x86)\Steam\userdata\<steam-account>\3493540\local\crash_dump\stdout.txt""")]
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
}
