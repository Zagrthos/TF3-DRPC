using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Services.GameLog;
using Tf3Drpc.Core.Structs.GameLog;

namespace Tf3Drpc.Core.Tests;

internal static class SampleFiles
{
    public static string GetPath(string name)
        => Path.Join(AppContext.BaseDirectory, "log-samples", name);

    [SuppressMessage("Design", "MA0045:Do not use blocking calls, even when the calling method must become async", Justification = "The sample logs are small local files, and synchronous tests read them (2026-12-27).")]
    public static string[] ReadLines(string name)
        => File.ReadAllLines(GetPath(name));

    public static List<TimedGameLogEvent> ReadEvents(string name)
    {
        string[] lines = ReadLines(name);
        List<TimedGameLogEvent> events = [with(lines.Length)];

        foreach (string line in lines)
        {
            if (GameLogParser.TryParse(line, out GameLogEntry entry)
                && GameLogEventClassifier.TryClassify(in entry, out GameLogEvent? gameEvent))
            {
                TimedGameLogEvent timed = new() { Timestamp = entry.Timestamp, GameEvent = gameEvent };
                events.Add(timed);
            }
        }

        return events;
    }
}
