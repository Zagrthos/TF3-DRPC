using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Services.GameLog;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.GameLog;

/// <summary>
/// Tests of <see cref="Tf3Drpc.Core.Services.GameLog.GameLogFollower"/>, which returns the lines appended to a growing log file, using temporary files.
/// </summary>
public sealed class GameLogFollowerTests : IDisposable
{
    private readonly string _directory = Path.Join(Path.GetTempPath(), "tf3drpc-tests-" + Guid.NewGuid().ToString("N"));
    private readonly GameLogFollower _follower = new();

    /// <summary>
    /// Creates a temporary directory for the log files of the test.
    /// </summary>
    public GameLogFollowerTests()
        => Directory.CreateDirectory(_directory);

    /// <summary>
    /// Deletes the temporary directory and the log files in it.
    /// </summary>
    public void Dispose()
        => Directory.Delete(_directory, recursive: true);

    private string PathOf(string name)
        => Path.Join(_directory, name);

    private static async Task AppendAsync(string path, byte[] bytes)
        => await File.AppendAllBytesAsync(path, bytes, TestContext.Current.CancellationToken);

    private static async Task AppendAsync(string path, string text)
        => await File.AppendAllTextAsync(path, text, TestContext.Current.CancellationToken);

    private async Task<GameLogReadResult> PollAsync(string path)
        => await _follower.PollAsync(path, TestContext.Current.CancellationToken);

    private async Task<List<GameLogReadResult>> PollRepeatedlyAsync(string path, int polls)
    {
        List<GameLogReadResult> results = [with(polls)];

        for (int i = 0; i < polls; i++)
        {
            results.Add(await PollAsync(path));
        }

        return results;
    }

    private async Task<List<(GameLogReadResult Result, int PendingBytes)>> AppendAndPollRepeatedlyAsync(string path, byte[] bytes, int times)
    {
        List<(GameLogReadResult Result, int PendingBytes)> polls = [with(times)];

        for (int i = 0; i < times; i++)
        {
            await AppendAsync(path, bytes);
            GameLogReadResult result = await PollAsync(path);
            polls.Add((result, _follower.PendingBytes));
        }

        return polls;
    }

    private async Task<(List<string> Lines, int Polls)> PollUntilAsync(string path, int lineCount)
    {
        List<string> lines = [];
        int polls = 0;

        while (lines.Count < lineCount && polls is < 10)
        {
            lines.AddRange((await PollAsync(path)).Lines);
            polls++;
        }

        return (lines, polls);
    }

    /// <summary>
    /// A copy of the session sample log is read in one poll as its 23 lines, identical to the file lines and without a restart.
    /// </summary>
    [Fact]
    public async Task SessionLogCopyYieldsAllLinesUnchangedAsync()
    {
        string path = PathOf("stdout.txt");
        File.Copy(SampleFiles.GetPath("session.log"), path);

        GameLogReadResult result = await PollAsync(path);

        Assert.Equal(23, result.Lines.Count);
        Assert.Equal(SampleFiles.ReadLines("session.log"), result.Lines);
        Assert.False(result.Restarted);
    }

    /// <summary>
    /// Each poll returns only the lines appended since the previous poll, and a poll without new data returns none.
    /// </summary>
    [Fact]
    public async Task IncrementalAppendsYieldOnlyNewLinesAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "one\r\ntwo\r\n");

        GameLogReadResult first = await PollAsync(path);
        GameLogReadResult idle = await PollAsync(path);
        await AppendAsync(path, "three\r\n");
        GameLogReadResult second = await PollAsync(path);

        Assert.Equal(["one", "two"], first.Lines);
        Assert.Empty(idle.Lines);
        Assert.Equal(["three"], second.Lines);
    }

    /// <summary>
    /// A line without a line break waits for the next poll and is returned complete once its line break has arrived.
    /// </summary>
    [Fact]
    public async Task PartialLineIsKeptUntilItsLineBreakArrivesAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "complete\nunfin");

        GameLogReadResult first = await PollAsync(path);
        await AppendAsync(path, "ished");
        GameLogReadResult second = await PollAsync(path);
        await AppendAsync(path, "\r\n");
        GameLogReadResult third = await PollAsync(path);

        Assert.Equal(["complete"], first.Lines);
        Assert.Empty(second.Lines);
        Assert.Equal(["unfinished"], third.Lines);
    }

    /// <summary>
    /// A multi-byte UTF-8 character that is split between two polls is decoded correctly once its remaining bytes arrive.
    /// </summary>
    [Fact]
    public async Task Utf8SequenceSplitAcrossReadsIsDecodedCorrectlyAsync()
    {
        string path = PathOf("log.txt");
        byte[] bytes = Encoding.UTF8.GetBytes("Holzfällerlager\r\n");
        int split = Array.IndexOf<byte>(bytes, 0xC3) + 1;
        await AppendAsync(path, bytes[..split]);

        GameLogReadResult first = await PollAsync(path);
        await AppendAsync(path, bytes[split..]);
        GameLogReadResult second = await PollAsync(path);

        Assert.Empty(first.Lines);
        Assert.Equal(["Holzfällerlager"], second.Lines);
    }

    /// <summary>
    /// Lines ending in CRLF and in LF are both split correctly, and an empty line is returned as an empty string.
    /// </summary>
    [Fact]
    public async Task CrlfAndLfAreBothAcceptedAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "a\r\nb\nc\r\n\nd\n");

        GameLogReadResult result = await PollAsync(path);

        Assert.Equal(["a", "b", "c", string.Empty, "d"], result.Lines);
    }

    /// <summary>
    /// A UTF-8 byte order mark at the start of the file is not part of the first line.
    /// </summary>
    [Fact]
    public async Task Utf8BomIsIgnoredAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, [0xEF, 0xBB, 0xBF]);
        await AppendAsync(path, "first\nsecond\n");

        GameLogReadResult result = await PollAsync(path);

        Assert.Equal(["first", "second"], result.Lines);
    }

    /// <summary>
    /// A file that is overwritten with shorter content is reported as restarted, is read from its beginning, and the old partial line is discarded.
    /// </summary>
    [Fact]
    public async Task TruncationRestartsAndReadsFromTheBeginningAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "old one\nold two\npartial");
        _ = await PollAsync(path);

        await File.WriteAllTextAsync(path, "new\n", TestContext.Current.CancellationToken);
        GameLogReadResult result = await PollAsync(path);
        await AppendAsync(path, "more\n");
        GameLogReadResult next = await PollAsync(path);

        Assert.True(result.Restarted);
        Assert.Equal(["new"], result.Lines);
        Assert.False(next.Restarted);
        Assert.Equal(["more"], next.Lines);
    }

    /// <summary>
    /// A file that is overwritten with content longer than the previous read offset is detected as rewritten, reported as restarted, and read from its beginning without the old partial line.
    /// </summary>
    [Fact]
    public async Task RewrittenLogLongerThanTheOldOffsetRestartsAndDropsThePartialLineAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "old\npartial");
        _ = await PollAsync(path);

        await File.WriteAllTextAsync(path, "new complete line\n", TestContext.Current.CancellationToken);
        GameLogReadResult result = await PollAsync(path);

        Assert.True(result.Restarted);
        Assert.Equal(["new complete line"], result.Lines);
    }

    /// <summary>
    /// A file that is overwritten with content of exactly the same length is detected as rewritten and reported as restarted.
    /// </summary>
    [Fact]
    public async Task RewrittenLogOfEqualLengthRestartsAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "old\n");
        _ = await PollAsync(path);

        await File.WriteAllTextAsync(path, "new\n", TestContext.Current.CancellationToken);
        GameLogReadResult result = await PollAsync(path);

        Assert.True(result.Restarted);
        Assert.Equal(["new"], result.Lines);
    }

    /// <summary>
    /// Appending lines to a file whose size is past the head fingerprint is never mistaken for a rewrite and yields exactly the new line each time.
    /// </summary>
    [Fact]
    public async Task OrdinaryAppendsBeyondTheFingerprintReportNoRestartAsync()
    {
        string path = PathOf("log.txt");
        string line = new string('x', 100) + "\n";
        await AppendAsync(path, line);
        _ = await PollAsync(path);

        List<(GameLogReadResult Result, int PendingBytes)> polls = await AppendAndPollRepeatedlyAsync(path, Encoding.UTF8.GetBytes(line), 6);

        Assert.All(polls, static poll =>
        {
            Assert.False(poll.Result.Restarted);
            Assert.Single(poll.Result.Lines);
        });
    }

    /// <summary>
    /// A line that grows beyond the maximum line length without a line break is dropped, the pending bytes stay within that limit, and reading resumes with the line that follows.
    /// </summary>
    [Fact]
    public async Task UnterminatedLineIsDroppedOnceTooLongAndTheNextLineIsReadAsync()
    {
        string path = PathOf("log.txt");
        byte[] chunk = new byte[4 * 1024 * 1024];
        Array.Fill(chunk, "x"u8[0]);
        await AppendAsync(path, "before\n");
        GameLogReadResult first = await PollAsync(path);

        List<(GameLogReadResult Result, int PendingBytes)> polls = await AppendAndPollRepeatedlyAsync(path, chunk, 6);
        await AppendAsync(path, "tail of the long line\nafter\n");
        GameLogReadResult recovered = await PollAsync(path);

        Assert.All(polls, static poll =>
        {
            Assert.Empty(poll.Result.Lines);
            Assert.True(poll.PendingBytes is <= GameLogConstants.MaxLineBytes);
        });
        Assert.Equal(["before"], first.Lines);
        Assert.Equal(["after"], recovered.Lines);
        Assert.Equal(0, _follower.PendingBytes);
    }

    /// <summary>
    /// A file of many two-byte lines is returned in several polls, each of at most the per-poll read limit, which together yield every line.
    /// </summary>
    [Fact]
    public async Task ManyShortLinesAreReadInBatchesOfAtMostTheCapAsync()
    {
        string path = PathOf("log.txt");
        const int LineCount = ((2 * GameLogConstants.MaxReadBytesPerPoll) + 1000) / 2;
        await AppendAsync(path, string.Concat(Enumerable.Repeat("x\n", LineCount)));

        List<GameLogReadResult> results = await PollRepeatedlyAsync(path, 3);

        Assert.All(results, static result =>
        {
            Assert.True((result.Lines.Count * 2) is <= GameLogConstants.MaxReadBytesPerPoll);
            Assert.NotEmpty(result.Lines);
        });
        Assert.Equal(LineCount, results.Sum(static result => result.Lines.Count));
        Assert.Empty((await PollAsync(path)).Lines);
    }

    /// <summary>
    /// A line just under the maximum length that is split across two polls is delivered whole, together with the line after it.
    /// </summary>
    [Fact]
    public async Task LineJustBelowTheLimitSpanningTwoPollsIsDeliveredAsync()
    {
        string path = PathOf("log.txt");
        string text = new('z', GameLogConstants.MaxLineBytes - 10);
        await AppendFillerUpToTheCapMinusAsync(path, 64);
        await AppendAsync(path, text + "\nafter\n");

        GameLogReadResult first = await PollAsync(path);
        int pending = _follower.PendingBytes;
        GameLogReadResult second = await PollAsync(path);

        Assert.Equal(64, pending);
        Assert.All(first.Lines, static line => Assert.Equal(63, line.Length));
        Assert.Equal([text, "after"], second.Lines);
    }

    /// <summary>
    /// A line over the maximum length that is split across two polls is skipped, and the line after it is delivered with no bytes left pending.
    /// </summary>
    [Fact]
    public async Task OversizedLineSpanningTwoPollsIsStillSkippedAsync()
    {
        string path = PathOf("log.txt");
        await AppendFillerUpToTheCapMinusAsync(path, 64);
        await AppendAsync(path, new string('z', GameLogConstants.MaxLineBytes + 10) + "\nafter\n");

        _ = await PollAsync(path);
        GameLogReadResult second = await PollAsync(path);

        Assert.Equal(["after"], second.Lines);
        Assert.Equal(0, _follower.PendingBytes);
    }

    /// <summary>
    /// An over-long line that begins just before the per-poll read limit and ends several polls later is skipped, so that only the preceding filler lines and the final line are returned.
    /// </summary>
    [Fact]
    public async Task OversizedLineStartingNearTheCapAndEndingLaterIsSkippedAcrossSeveralPollsAsync()
    {
        string path = PathOf("log.txt");
        await AppendFillerUpToTheCapMinusAsync(path, 64);
        await AppendAsync(path, new string('z', GameLogConstants.MaxReadBytesPerPoll + 10) + "\nafter\n");

        List<string> lines = [.. (await PollRepeatedlyAsync(path, 4)).SelectMany(static result => result.Lines)];

        Assert.Equal(65535, lines.Count - 1);
        Assert.Equal("after", lines[^1]);
    }

    private static async Task AppendFillerUpToTheCapMinusAsync(string path, int missing)
    {
        string line = new string('f', 63) + "\n";

        await AppendAsync(path, string.Concat(Enumerable.Repeat(line, (GameLogConstants.MaxReadBytesPerPoll - missing) / 64)));
    }

    /// <summary>
    /// An over-long line that begins and ends within one poll is skipped, and the lines before and after it are delivered.
    /// </summary>
    [Fact]
    public async Task OversizedLineCompletedWithinOnePollIsSkippedAsync()
    {
        string path = PathOf("log.txt");
        byte[] chunk = new byte[GameLogConstants.MaxLineBytes + 10];
        Array.Fill(chunk, "x"u8[0]);
        await AppendAsync(path, "one\n");
        await AppendAsync(path, chunk);
        await AppendAsync(path, "\ntwo\n");

        GameLogReadResult result = await PollAsync(path);

        Assert.Equal(["one", "two"], result.Lines);
    }

    /// <summary>
    /// A partial line of half the maximum length that is followed by a short ending in a later poll is returned as one complete line.
    /// </summary>
    [Fact]
    public async Task PartialLineBelowTheLimitStillCompletesAfterLargeChunksAsync()
    {
        string path = PathOf("log.txt");
        byte[] chunk = new byte[GameLogConstants.MaxLineBytes / 2];
        Array.Fill(chunk, "y"u8[0]);
        await AppendAsync(path, chunk);
        _ = await PollAsync(path);
        await AppendAsync(path, "end\n");
        GameLogReadResult result = await PollAsync(path);

        string item = Assert.Single(result.Lines);
        Assert.EndsWith("yend", item, StringComparison.Ordinal);
    }

    /// <summary>
    /// A file that is missing yields no lines and no restart, and after the file has been deleted again the follower keeps its position and yields no lines.
    /// </summary>
    [Fact]
    public async Task MissingFileGivesNoLinesAndKeepsPositionAsync()
    {
        string path = PathOf("log.txt");

        GameLogReadResult missing = await PollAsync(path);
        await AppendAsync(path, "a\n");
        GameLogReadResult first = await PollAsync(path);
        File.Delete(path);
        GameLogReadResult deleted = await PollAsync(path);

        Assert.Empty(missing.Lines);
        Assert.False(missing.Restarted);
        Assert.Equal(["a"], first.Lines);
        Assert.Empty(deleted.Lines);
        Assert.False(deleted.Restarted);
    }

    /// <summary>
    /// Polling a different path than before reads that file from its beginning and reports a restart.
    /// </summary>
    [Fact]
    public async Task PathChangeRestartsFromTheBeginningAsync()
    {
        string first = PathOf("a.txt");
        string second = PathOf("b.txt");
        await AppendAsync(first, "a1\na2\n");
        await AppendAsync(second, "b1\n");

        GameLogReadResult firstResult = await PollAsync(first);
        GameLogReadResult secondResult = await PollAsync(second);

        Assert.False(firstResult.Restarted);
        Assert.True(secondResult.Restarted);
        Assert.Equal(["b1"], secondResult.Lines);
    }

    /// <summary>
    /// A file that another stream still holds open for writing can be read, and later writes to it are picked up by the next poll.
    /// </summary>
    [Fact]
    public async Task FileHeldOpenForWritingCanBeFollowedAsync()
    {
        string path = PathOf("log.txt");
        await using FileStream writer = new(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);

        await writer.WriteAsync("one\r\n"u8.ToArray(), TestContext.Current.CancellationToken);
        await writer.FlushAsync(TestContext.Current.CancellationToken);
        GameLogReadResult first = await PollAsync(path);
        await writer.WriteAsync("two\r\n"u8.ToArray(), TestContext.Current.CancellationToken);
        await writer.FlushAsync(TestContext.Current.CancellationToken);
        GameLogReadResult second = await PollAsync(path);

        Assert.Equal(["one"], first.Lines);
        Assert.Equal(["two"], second.Lines);
    }

    /// <summary>
    /// A file larger than the per-poll read limit is read over several polls that together return all 100,000 lines in order.
    /// </summary>
    [Fact]
    public async Task LargeInitialReadReturnsEveryLineAsync()
    {
        string path = PathOf("big.txt");
        const int LineCount = 100_000;
        IEnumerable<string> written = Enumerable.Range(0, LineCount).Select(static number => string.Create(CultureInfo.InvariantCulture, $"[line {number}] some padding text to grow the file\r\n"));
        await AppendAsync(path, string.Concat(written));

        (List<string> lines, int polls) = await PollUntilAsync(path, LineCount);

        Assert.True(new FileInfo(path).Length is > GameLogConstants.MaxReadBytesPerPoll);
        Assert.True(polls is > 1);
        Assert.Equal(LineCount, lines.Count);
        Assert.Equal("[line 99999] some padding text to grow the file", lines[LineCount - 1]);
    }

    /// <summary>
    /// Polling with an already cancelled token throws an <see cref="System.OperationCanceledException"/>.
    /// </summary>
    [Fact]
    public async Task CancelledTokenThrowsAsync()
    {
        string path = PathOf("log.txt");
        await AppendAsync(path, "a\n");
        using CancellationTokenSource source = new();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await _follower.PollAsync(path, source.Token));
    }
}
