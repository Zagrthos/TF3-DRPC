using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Structs.GameLog;

namespace Tf3Drpc.Core.Services.GameLog;

/// <summary>
/// Reads the new lines of the game log and turns them into timed events. Call it from one loop only.
/// </summary>
internal sealed class GameLogReader(TimeProvider timeProvider)
{
    private readonly TimeProvider _timeProvider = timeProvider;
    private GameLogFollower _follower = new();
    private string? _confirmedPath;
    private DateTimeOffset? _confirmedNotWrittenBefore;

    /// <summary>
    /// Tells whether the file was last written before <paramref name="notWrittenBefore"/> (less the start tolerance) or after <paramref name="now"/> (plus a tolerance), which makes it not the running session's.
    /// </summary>
    public static bool IsStale(string path, DateTimeOffset? notWrittenBefore, in DateTimeOffset now)
    {
        if (notWrittenBefore is not DateTimeOffset limit)
            return false;

        DateTimeOffset written = new(File.GetLastWriteTimeUtc(path));

        // A file dated in the future comes from a clock that was set back, so it proves nothing about the running process.
        return (written < (limit - GameStateConstants.ProcessStartTolerance)) || (written > (now + GameStateConstants.FutureLogTolerance));
    }

    /// <summary>
    /// Tells whether the file belongs to the previous session. A file once found current for the same limit stays current.
    /// </summary>
    public bool IsPreviousSession(string path, DateTimeOffset? notWrittenBefore)
    {
        // Without this memory a clock that is set back would make the file of the running session look old.
        if (string.Equals(_confirmedPath, path, StringComparison.Ordinal) && (_confirmedNotWrittenBefore == notWrittenBefore))
            return false;

        if (IsStale(path, notWrittenBefore, _timeProvider.GetUtcNow()))
            return true;

        _confirmedPath = path;
        _confirmedNotWrittenBefore = notWrittenBefore;

        return false;
    }

    /// <summary>
    /// Forgets the read position and the confirmed file, so the next poll reads the file from the start.
    /// </summary>
    public void Restart()
    {
        _follower = new GameLogFollower();
        _confirmedPath = null;
        _confirmedNotWrittenBefore = null;
    }

    /// <summary>
    /// Reads the lines added since the last poll. A stale file is not read.
    /// </summary>
    public async Task<GameLogPollResult> PollAsync(string path, DateTimeOffset? notWrittenBefore, CancellationToken cancellationToken)
    {
        if (IsPreviousSession(path, notWrittenBefore))
            return new GameLogPollResult() { Events = [] };

        GameLogReadResult read = await _follower.PollAsync(path, cancellationToken);
        List<TimedGameLogEvent> events = [];

        for (int i = 0; i < read.Lines.Count; i++)
        {
            if (GameLogParser.TryParse(read.Lines[i], out GameLogEntry entry)
                && GameLogEventClassifier.TryClassify(in entry, out GameLogEvent? gameEvent))
            {
                TimedGameLogEvent timedEvent = new() { Timestamp = entry.Timestamp, GameEvent = gameEvent };
                events.Add(timedEvent);
            }
        }

        return new GameLogPollResult() { Events = events, Restarted = read.Restarted };
    }
}
