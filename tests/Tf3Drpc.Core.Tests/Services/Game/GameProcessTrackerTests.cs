using System;

using Tf3Drpc.Core.Services.Game;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Game;

/// <summary>
/// Tests of <see cref="GameProcessTracker"/>, covering when an update counts as a new game process.
/// </summary>
public sealed class GameProcessTrackerTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 14, 12, 0, 0, TimeSpan.Zero);
    private readonly GameProcessTracker _tracker = new();

    /// <summary>
    /// Starting again after a stopped update is a new process even when the start time equals the earlier one, and the start time is cleared while stopped.
    /// </summary>
    [Fact]
    public void StopAndStartAgainIsANewProcessEvenWithTheSameStartTime()
    {
        _ = _tracker.Update(running: true, Start);

        Assert.False(_tracker.Update(running: false, startedAt: null));
        Assert.Null(_tracker.StartedAt);
        Assert.True(_tracker.Update(running: true, Start));
    }
}
