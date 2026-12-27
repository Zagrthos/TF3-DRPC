using System;

using Microsoft.Extensions.Time.Testing;

namespace Tf3Drpc.Core.Tests;

/// <summary>
/// A clock whose time of day can be corrected while the time that has passed stays the same, as on a computer.
/// </summary>
internal sealed class FakeClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    /// <summary>
    /// FakeTimeProvider counts its timestamps from the time of day, so a correction would look like time that has passed.
    /// </summary>
    private long _correctedTicks;

    public override long GetTimestamp()
        => base.GetTimestamp() - _correctedTicks;

    /// <summary>
    /// Sets the time of day, also back, without letting time pass.
    /// </summary>
    public void CorrectTime(in DateTimeOffset value)
    {
        _correctedTicks += (value - GetUtcNow()).Ticks;
        AdjustTime(value);
    }
}
