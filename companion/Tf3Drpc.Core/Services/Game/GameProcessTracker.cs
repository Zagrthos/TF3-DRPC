using System;

namespace Tf3Drpc.Core.Services.Game;

/// <summary>
/// Decides from the process checks whether a new game process has started.
/// </summary>
internal sealed class GameProcessTracker
{
    /// <summary>
    /// Gets whether the last check found the game process.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Gets the start time of the running process, if it is known.
    /// </summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>
    /// Takes the result of a process check. Returns whether a new process has started since the last one.
    /// </summary>
    public bool Update(bool running, DateTimeOffset? startedAt)
    {
        if (running != IsRunning)
        {
            IsRunning = running;
            StartedAt = (running) ? startedAt : null;

            return running;
        }

        if (!running || (startedAt is null))
            return false;

        // A start time that was unknown before or is unreadable now belongs to the same process.
        bool replaced = (StartedAt is DateTimeOffset known) && (known != startedAt);
        StartedAt = startedAt;

        return replaced;
    }
}
