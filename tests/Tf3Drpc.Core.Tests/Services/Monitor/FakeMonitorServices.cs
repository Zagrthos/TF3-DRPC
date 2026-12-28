using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Tests.Services.Monitor;

/// <summary>
/// Stands in for the six sources and sinks of the monitor. Records every call and is configured through its properties.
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
    {
        LoadedTexts texts = new() { GameDirectory = gameDirectory, LanguageCode = language.Code, GameLanguageCode = gameLanguage.Code };
        LoadedGameTexts.Add(texts);
    }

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
