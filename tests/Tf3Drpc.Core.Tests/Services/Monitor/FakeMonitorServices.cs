using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Tests.Services.Monitor;

internal sealed record LoggedEntry(LogLevel Level, string Message, Exception? Exception);

internal sealed record LoadedTexts(string? GameDirectory, string LanguageCode, string GameLanguageCode);

/// <summary>
/// Stands in for the six sources and sinks of the monitor; records every call and is configured through its properties.
/// </summary>
internal sealed class FakeMonitorServices : IGameProcessSource, IGamePathResolver, ISettingsSource, ILanguageResolver, IPresenceBuilder, IPresenceSink
{
    public GameProcessInfo Process { get; set; }

    public Exception? CheckException { get; set; }

    public int CheckCount { get; private set; }

    public GamePaths Paths { get; set; }

    public List<string?> ResolvedExecutables { get; } = [];

    public AppSettings Settings { get; set; } = new();

    public AppSettings Current
        => Settings;

    public string? GameLanguageCode { get; set; }

    public List<string?> ProfileReads { get; } = [];

    public List<LoadedTexts> LoadedGameTexts { get; } = [];

    public bool BuildsPresence { get; set; } = true;

    public List<GameStateSnapshot> BuiltSnapshots { get; } = [];

    public bool IsConnected { get; set; }

    public Exception? UpdateException { get; set; }

    public List<PresenceContent?> Updates { get; } = [];

    public GameProcessInfo Check()
    {
        CheckCount++;

        if (CheckException is not null)
            throw CheckException;

        return Process;
    }

    public GamePaths ResolveGamePaths(string? runningExecutablePath)
    {
        ResolvedExecutables.Add(runningExecutablePath);

        return Paths;
    }

    public LanguageInfo Resolve(string setting, string? gameLanguageCode)
        => LanguageCatalog.Resolve(setting, gameLanguageCode);

    public string? ReadGameLanguageCode(string? profilePath)
    {
        ProfileReads.Add(profilePath);

        return GameLanguageCode;
    }

    public void LoadGameTexts(string? gameDirectory, LanguageInfo language, LanguageInfo gameLanguage)
        => LoadedGameTexts.Add(new LoadedTexts(gameDirectory, language.Code, gameLanguage.Code));

    public bool TryBuild(in GameStateSnapshot snapshot, LanguageInfo language, out PresenceContent content)
    {
        BuiltSnapshots.Add(snapshot);
        content = new PresenceContent() { Details = snapshot.State.ToString(), State = language.Code };

        return BuildsPresence && (snapshot.State is not GameState.NotRunning);
    }

    public Task UpdateAsync(PresenceContent? desired, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Updates.Add(desired);

        return (UpdateException is null) ? Task.CompletedTask : Task.FromException(UpdateException);
    }
}

internal sealed class RecordingMonitorLogger : ILogger<GameMonitor>
{
    public List<LoggedEntry> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
        => null;

    public bool IsEnabled(LogLevel logLevel)
        => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        => Entries.Add(new LoggedEntry(logLevel, formatter(state, exception), exception));

    public int Count(string messageStart)
    {
        int count = 0;

        foreach (LoggedEntry entry in Entries)
        {
            if (entry.Message.StartsWith(messageStart, StringComparison.Ordinal))
                count++;
        }

        return count;
    }
}
