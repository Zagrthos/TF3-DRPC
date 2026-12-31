using System;

using Tf3Drpc.Core.Enums.GameLog;
using Tf3Drpc.Core.Services.GameLog;
using Tf3Drpc.Core.Structs.GameLog;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.GameLog;

/// <summary>
/// Tests of <see cref="Tf3Drpc.Core.Services.GameLog.GameLogParser"/> on the sample game logs and on hand-written lines, valid and invalid.
/// </summary>
public sealed class GameLogParserTests
{
    private const string GameReadyLine = "[2026-10-13 21:15:24Z - MESSAGE  - Main Thread      - Main           ]  Game is ready";

    /// <summary>
    /// The first line of the session sample log parses as a single-line message with a UTC timestamp, the message level and the text of the startup message.
    /// </summary>
    [Fact]
    public void SessionLogFirstLineIsSingleLineMessage()
    {
        string[] lines = SampleFiles.ReadLines("session.log");

        bool parsed = GameLogParser.TryParse(lines[0], out GameLogEntry entry);

        Assert.True(parsed);
        Assert.Equal(new DateTimeOffset(2026, 10, 13, 21, 20, 43, TimeSpan.Zero), entry.Timestamp);
        Assert.Equal(TimeSpan.Zero, entry.Timestamp.Offset);
        Assert.Equal(GameLogLevel.Message, entry.Level);
        Assert.Equal("Application startup. Hello!", entry.Message);
        Assert.False(entry.StartsMultiLine);
    }

    /// <summary>
    /// A session log line whose category is written in full-width characters parses, and its message is kept.
    /// </summary>
    [Fact]
    public void SessionLogFullWidthCategoryParses()
    {
        string[] lines = SampleFiles.ReadLines("session.log");

        bool parsed = GameLogParser.TryParse(lines[7], out GameLogEntry entry);

        Assert.True(parsed);
        Assert.StartsWith("new ModHubMod was installed", entry.Message, StringComparison.Ordinal);
        Assert.False(entry.StartsMultiLine);
    }

    /// <summary>
    /// A session log message with non-ASCII characters (an umlaut in a place name) parses with those characters intact.
    /// </summary>
    [Fact]
    public void SessionLogNonAsciiMessageIsKept()
    {
        string[] lines = SampleFiles.ReadLines("session.log");

        bool parsed = GameLogParser.TryParse(lines[14], out GameLogEntry entry);

        Assert.True(parsed);
        Assert.Contains("Holzfällerlager", entry.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// The error entry of the crash sample log parses as a multi-line entry with the message "Ungraceful exit", and the continuation line after it does not parse.
    /// </summary>
    [Fact]
    public void CrashLogErrorEntryStartsMultiLine()
    {
        string[] lines = SampleFiles.ReadLines("crash.log");

        bool parsed = GameLogParser.TryParse(lines[5], out GameLogEntry entry);

        Assert.True(parsed);
        Assert.Equal(GameLogLevel.Error, entry.Level);
        Assert.Equal("Ungraceful exit", entry.Message);
        Assert.True(entry.StartsMultiLine);
        Assert.False(GameLogParser.TryParse(lines[6], out GameLogEntry _));
    }

    /// <summary>
    /// The verbose entry on the first line of the crash sample log parses with the verbose level and the message "Exception type: Lua error".
    /// </summary>
    [Fact]
    public void CrashLogVerboseEntryParses()
    {
        string[] lines = SampleFiles.ReadLines("crash.log");

        bool parsed = GameLogParser.TryParse(lines[0], out GameLogEntry entry);

        Assert.True(parsed);
        Assert.Equal(GameLogLevel.Verbose, entry.Level);
        Assert.Equal("Exception type: Lua error", entry.Message);
    }

    /// <summary>
    /// A header line with a trailing carriage return parses and the carriage return is not part of the message.
    /// </summary>
    [Fact]
    public void LineWithTrailingCarriageReturnDropsIt()
    {
        bool parsed = GameLogParser.TryParse(GameReadyLine + "\r", out GameLogEntry entry);

        Assert.True(parsed);
        Assert.Equal("Game is ready", entry.Message);
    }

    /// <summary>
    /// A line that is not a header (empty, a continuation, wrong spacing after the bracket, an impossible date or an unknown level) is rejected and leaves a default entry.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("    | continuation")]
    [InlineData("[2026-10-13 21:15:24Z - MESSAGE  - Main Thread      - Main           ] Game is ready")]
    [InlineData("[2026-13-45 99:99:99Z - MESSAGE  - Main Thread      - Main           ]  Game is ready")]
    [InlineData("[2026-10-13 21:15:24Z - LOUD     - Main Thread      - Main           ]  Game is ready")]
    public void NonEntriesAreRejected(string line)
    {
        bool parsed = GameLogParser.TryParse(line, out GameLogEntry entry);

        Assert.False(parsed);
        Assert.Equal(default, entry);
    }
}
