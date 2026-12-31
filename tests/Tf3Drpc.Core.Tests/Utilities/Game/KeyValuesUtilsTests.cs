using System;

using Tf3Drpc.Core.Utilities.Game;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.Game;

/// <summary>
/// Tests of <see cref="KeyValuesUtils"/>, which reads the library paths from Steam's <c language="text">libraryfolders.vdf</c>.
/// </summary>
public sealed class KeyValuesUtilsTests
{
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
    /// A text that is empty or blank, ends within an escape or holds only braces, a quote or a comment gives no value and does not throw.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t")]
    [InlineData("}}}{{{")]
    [InlineData("\"")]
    [InlineData("""\\\""")]
    [InlineData("// only a comment")]
    public void CollectValuesWithoutAPairGivesNothing(string text)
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
