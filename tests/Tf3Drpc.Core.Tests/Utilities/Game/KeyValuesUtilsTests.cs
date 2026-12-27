using System;

using Tf3Drpc.Core.Utilities.Game;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.Game;

/// <summary>
/// Tests of <see cref="KeyValuesUtils"/>, which reads the library paths from Steam's <c language="text">libraryfolders.vdf</c>.
/// </summary>
public sealed class KeyValuesUtilsTests
{
    private const string WindowsFile = "\"libraryfolders\"\r\n{\r\n\t\"0\"\r\n\t{\r\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\r\n\t\t\"label\"\t\t\"\"\r\n\t\t\"contentid\"\t\t\"1234567890123456789\"\r\n\t\t\"totalsize\"\t\t\"0\"\r\n\t\t\"apps\"\r\n\t\t{\r\n\t\t\t\"228980\"\t\t\"214052438\"\r\n\t\t}\r\n\t}\r\n\t\"1\"\r\n\t{\r\n\t\t\"path\"\t\t\"D:\\\\SteamLibrary\"\r\n\t\t\"label\"\t\t\"Games\"\r\n\t\t\"apps\"\r\n\t\t{\r\n\t\t\t\"3493540\"\t\t\"9876543210\"\r\n\t\t}\r\n\t}\r\n}\r\n";
    private const string MacFile = "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"/Users/anna/Library/Application Support/Steam\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"3493540\"\t\t\"9876543210\"\n\t\t}\n\t}\n\t\"1\"\n\t{\n\t\t\"path\"\t\t\"/Volumes/Games/SteamLibrary\"\n\t}\n}\n";

    /// <summary>
    /// The file of a Windows computer gives both library paths with their escaped backslashes resolved, and nothing from the other keys.
    /// </summary>
    [Fact]
    public void CollectValuesReadsAWindowsFile()
        => Assert.Equal<string>(["""C:\Program Files (x86)\Steam""", """D:\SteamLibrary"""], KeyValuesUtils.CollectValues(WindowsFile, "path"), StringComparer.Ordinal);

    /// <summary>
    /// The file of a Mac gives both library paths, one with a space and one on another volume.
    /// </summary>
    [Fact]
    public void CollectValuesReadsAMacFile()
        => Assert.Equal<string>(["/Users/anna/Library/Application Support/Steam", "/Volumes/Games/SteamLibrary"], KeyValuesUtils.CollectValues(MacFile, "path"), StringComparer.Ordinal);

    /// <summary>
    /// The key is matched without regard to letter case, and a value of another key is not returned.
    /// </summary>
    [Fact]
    public void CollectValuesMatchesTheKeyWithoutCase()
        => Assert.Equal<string>(["a", "b"], KeyValuesUtils.CollectValues("\"Path\" \"a\" \"PATH\" \"b\" \"paths\" \"c\"", "path"), StringComparer.Ordinal);

    /// <summary>
    /// The escapes backslash, quote, newline and tab are resolved, and an unknown escape keeps its character.
    /// </summary>
    [Fact]
    public void CollectValuesResolvesEscapes()
        => Assert.Equal<string>(["a\\b\"c\nd\te"], KeyValuesUtils.CollectValues("\"path\" \"a\\\\b\\\"c\\nd\\te\"", "path"), StringComparer.Ordinal);

    /// <summary>
    /// Comments, unquoted tokens and a key that names a block rather than a value are handled: a block called "path" gives no value, but a pair inside it does.
    /// </summary>
    [Fact]
    public void CollectValuesHandlesCommentsUnquotedTokensAndBlocks()
        => Assert.Equal<string>
        (
            ["x", "y"],
            KeyValuesUtils.CollectValues("// comment\r\n\"a\" { path x // trailing\r\n \"path\" { \"path\" \"y\" } }", "path"),
            StringComparer.Ordinal
        );

    /// <summary>
    /// A text that is empty, blank or no key-value text at all gives no value and does not throw.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t")]
    [InlineData("}}}{{{")]
    [InlineData("\"")]
    [InlineData("""\\\""")]
    [InlineData("\0\u0001\uFFFF")]
    [InlineData("// only a comment")]
    public void CollectValuesOfGarbageGivesNothing(string text)
        => Assert.Empty(KeyValuesUtils.CollectValues(text, "path"));

    /// <summary>
    /// A text that breaks off inside a quoted value gives the part that was written, one that breaks off after the key gives nothing, and a lone backslash at the end stays a backslash.
    /// </summary>
    [Fact]
    public void CollectValuesToleratesATruncatedText()
    {
        Assert.Equal<string>(["""C:\Pro"""], KeyValuesUtils.CollectValues("\"path\" \"C:\\\\Pro", "path"), StringComparer.Ordinal);
        Assert.Empty(KeyValuesUtils.CollectValues("\"path\"", "path"));
        Assert.Equal<string>(["""a\"""], KeyValuesUtils.CollectValues("\"path\" \"a\\", "path"), StringComparer.Ordinal);
    }
}
