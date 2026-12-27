using System;
using System.Collections.Generic;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Structs.Game;

namespace Tf3Drpc.Core.Utilities.Game;

/// <summary>
/// Chooses between the Steam accounts of the machine.
/// </summary>
internal static class UserDataUtils
{
    /// <summary>
    /// Returns the folder of the account whose game log was written last. Without any log it is the first account, and without accounts <see langword="null"/>.
    /// </summary>
    public static string? ChooseFolder(IReadOnlyList<UserDataCandidate> candidates, in DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        DateTimeOffset latestPlausible = now + GameStateConstants.FutureLogTolerance;
        string? best = null;
        DateTimeOffset bestTime = DateTimeOffset.MinValue;
        string? bestFuture = null;
        DateTimeOffset bestFutureTime = DateTimeOffset.MinValue;

        for (int i = 0; i < candidates.Count; i++)
        {
            UserDataCandidate candidate = candidates[i];
            DateTimeOffset written = candidate.LogWritten ?? DateTimeOffset.MinValue;

            // Such a date comes from a clock that was set back, so this log wins only when every log is dated like that.
            if (written > latestPlausible)
            {
                if ((bestFuture is null) || (written > bestFutureTime))
                {
                    bestFuture = candidate.Folder;
                    bestFutureTime = written;
                }
            }
            else if ((best is null) || (written > bestTime))
            {
                best = candidate.Folder;
                bestTime = written;
            }
        }

        return best ?? bestFuture;
    }
}
