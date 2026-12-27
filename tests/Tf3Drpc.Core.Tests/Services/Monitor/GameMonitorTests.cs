using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Monitor;
using Tf3Drpc.Core.Structs.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Monitor;

/// <summary>
/// Tests of <see cref="GameMonitor"/> ticks, using fake services and real log files in a temporary folder, covering path resolution, log reading, profile and language handling, state changes and failures.
/// </summary>
public sealed class GameMonitorTests : IDisposable
{
    private const string ExecutablePath = "/games/TransportFever3";
    private const string ProfilePath = "/games/userdata/profile.lua";
    private const string GameDirectory = "/games/Transport Fever 3";
    private const string StartupMessage = "Application startup. Hello!";
    private const string MainMenuMessage = "Main menu is ready";
    private const string ReadyMessage = "Game is ready";
    private const string LoadingMessage = "Loading game from file Archipelago2";
    private const string BuildMessage = "Starting up build version: 40420, build name \"Build\"";
    private const string UnrelatedMessage = "Saved settings to settings.lua";
    private static readonly DateTimeOffset Start = new(2026, 10, 22, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan PathRetry = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ProfileRead = TimeSpan.FromSeconds(30);
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "tf3drpc-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _logPath;
    private readonly SettableTimeProvider _clock = new() { Now = Start.AddSeconds(10) };
    private readonly FakeMonitorServices _services = new();
    private readonly RecordingMonitorLogger _logger = new();
    private readonly GameMonitor _monitor;

    /// <summary>
    /// Creates a unique temporary folder named with the prefix "tf3drpc-tests-", points the log path at a "stdout.txt" in it that the tests write themselves, configures a running game process with complete paths and builds the monitor on the fake services, a settable clock and a recording logger.
    /// </summary>
    public GameMonitorTests()
    {
        Directory.CreateDirectory(_directory);
        _logPath = Path.Combine(_directory, "stdout.txt");
        _services.Process = Running(Start);
        _services.Paths = CompletePaths(_logPath);
        _monitor = new GameMonitor(_services, _services, _services, _services, _services, _services, _clock, _logger);
    }

    /// <summary>
    /// Deletes the temporary folder and every file in it.
    /// </summary>
    public void Dispose()
        => Directory.Delete(_directory, recursive: true);

    private static GameProcessInfo Running(in DateTimeOffset startedAt)
        => new() { IsRunning = true, ExecutablePath = ExecutablePath, StartTime = startedAt };

    private static GamePaths CompletePaths(string logPath)
        => new() { LogPath = logPath, ProfilePath = ProfilePath, GameDirectory = GameDirectory };

    private static string Line(in DateTimeOffset timestamp, string message)
        => string.Create(CultureInfo.InvariantCulture, $"[{timestamp.UtcDateTime:yyyy-MM-dd HH:mm:ss}Z - MESSAGE  - Main Thread      - Main           ]  {message}\r\n");

    private static void SetWritten(string path, in DateTimeOffset written)
        => File.SetLastWriteTimeUtc(path, written.UtcDateTime);

    private void WriteLog(string content, in DateTimeOffset written)
        => WriteLog(_logPath, content, written);

    private static void WriteLog(string path, string content, in DateTimeOffset written)
    {
        File.WriteAllText(path, content);
        SetWritten(path, written);
    }

    private void AppendLog(string content, in DateTimeOffset written)
    {
        File.AppendAllText(_logPath, content);
        SetWritten(_logPath, written);
    }

    private Task<AppStatus?> TickAsync()
        => _monitor.TickAsync(TestContext.Current.CancellationToken);

    private async Task<AppStatus?> TickAfterAsync(TimeSpan elapsed)
    {
        _clock.Now += elapsed;

        return await TickAsync();
    }

    private PresenceContent? LastUpdate()
        => _services.Updates[^1];

    /// <summary>
    /// When no game is running, a tick clears the presence and reports no status change, and a second identical tick again reports no change while the monitor stays in the not-running state.
    /// </summary>
    [Fact]
    public async Task NoGameClearsThePresenceAndTheSecondIdenticalTickReportsNoChangeAsync()
    {
        _services.Process = default;

        AppStatus? first = await TickAsync();
        AppStatus? second = await TickAsync();

        Assert.Null(first);
        Assert.Null(second);
        Assert.Equal(GameState.NotRunning, _monitor.Status.Game.State);
        Assert.Equal([null, null], _services.Updates);
        Assert.Equal([null], _services.ResolvedExecutables);
        Assert.Equal(0, _logger.Count("The game started"));
    }

    /// <summary>
    /// A change in the Discord connection state is returned in the status of the tick, logged once, and not reported again by an unchanged tick.
    /// </summary>
    [Fact]
    public async Task DiscordConnectionChangeShowsInTheReturnedStatusAndIsLoggedAsync()
    {
        _services.Process = default;
        _services.IsConnected = true;

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.True(status.Value.DiscordConnected);
        Assert.Equal(status.Value, _monitor.Status);
        Assert.Equal(1, _logger.Count("Discord connection: True."));
        Assert.Null(await TickAsync());
    }

    /// <summary>
    /// When the game starts, the monitor resolves the paths once, reads the log from its beginning and publishes the playing state with the game build, the presence texts and the matching log messages.
    /// </summary>
    [Fact]
    public async Task GameStartsResolvesPathsReadsTheLogFromTheStartAndPublishesTheStateAsync()
    {
        WriteLog(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(3), MainMenuMessage) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal(GameState.Playing, status.Value.Game.State);
        Assert.Equal(40420, status.Value.Game.GameBuild);
        Assert.Equal("Playing", status.Value.PresenceDetails);
        Assert.Equal("en", status.Value.PresenceState);
        Assert.Equal("Playing", LastUpdate()?.Details);
        Assert.Equal([ExecutablePath], _services.ResolvedExecutables);
        Assert.Equal(1, _logger.Count($"The game started. Executable: {ExecutablePath}."));
        Assert.Equal(1, _logger.Count("Game paths: log"));
        Assert.Equal(1, _logger.Count("Game log: 4 new event(s), restarted: False."));
        Assert.Equal(1, _logger.Count("Game state: Playing"));
        Assert.Equal(1, _logger.Count("Game build: 40420."));
    }

    /// <summary>
    /// New lines appended to the log are read on the next tick and change the state to loading, while a tick without new lines reports no change.
    /// </summary>
    [Fact]
    public async Task NewLogLinesAreReadOnTheNextTickAndAnUnchangedTickReportsNoChangeAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        AppStatus? unchanged = await TickAsync();
        AppendLog(Line(Start.AddSeconds(8), LoadingMessage), Start.AddSeconds(8));
        AppStatus? loading = await TickAsync();

        Assert.Null(unchanged);
        Assert.NotNull(loading);
        Assert.Equal(GameState.Loading, loading.Value.Game.State);
        Assert.Equal("Loading", LastUpdate()?.Details);
    }

    /// <summary>
    /// Log lines timestamped before the process start are ignored, while a later line from the current session is applied.
    /// </summary>
    [Fact]
    public async Task LogLinesFromBeforeTheProcessStartAreIgnoredAsync()
    {
        WriteLog(Line(Start.AddHours(-1), ReadyMessage), Start.AddSeconds(5));

        AppStatus? old = await TickAsync();
        AppendLog(Line(Start.AddSeconds(3), MainMenuMessage), Start.AddSeconds(6));
        AppStatus? current = await TickAsync();

        Assert.Equal(GameState.Starting, old?.Game.State);
        Assert.NotNull(current);
        Assert.Equal(GameState.MainMenu, current.Value.Game.State);
    }

    /// <summary>
    /// A log file last written before the process start belongs to an earlier session and is not read at all, so the state stays at starting.
    /// </summary>
    [Fact]
    public async Task LogWrittenBeforeTheProcessStartIsNotReadAsync()
    {
        WriteLog(Line(Start.AddHours(-1), ReadyMessage), Start.AddMinutes(-30));

        AppStatus? status = await TickAsync();

        Assert.Equal(GameState.Starting, status?.Game.State);
        Assert.Equal(0, _logger.Count("Game log:"));
    }

    /// <summary>
    /// A game build that has not changed is logged only once even though the state changes from main menu to playing.
    /// </summary>
    [Fact]
    public async Task UnchangedGameBuildIsLoggedOnlyOnceAcrossStateChangesAsync()
    {
        WriteLog(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(3), MainMenuMessage), Start.AddSeconds(3));

        AppStatus? menu = await TickAsync();
        AppendLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(6));
        AppStatus? playing = await TickAsync();

        Assert.Equal(GameState.MainMenu, menu?.Game.State);
        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.Equal(40420, playing?.Game.GameBuild);
        Assert.Equal(1, _logger.Count("Game build: 40420."));
    }

    /// <summary>
    /// When the presence builder produces nothing, the playing state clears the presence and the status carries no presence details.
    /// </summary>
    [Fact]
    public async Task PresenceBuilderSaysNothingClearsThePresenceWhileTheGameRunsAsync()
    {
        _services.BuildsPresence = false;
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal(GameState.Playing, status.Value.Game.State);
        Assert.Null(status.Value.PresenceDetails);
        Assert.Null(LastUpdate());
    }

    /// <summary>
    /// Game paths that lack the log and profile are resolved again only after the 15-second retry interval, and the complete paths found then are used and logged once.
    /// </summary>
    [Fact]
    public async Task IncompletePathsAreResolvedAgainOnlyAtTheRetryIntervalAsync()
    {
        _services.Paths = new GamePaths() { GameDirectory = GameDirectory };
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();
        _services.Paths = CompletePaths(_logPath);

        _ = await TickAfterAsync(PathRetry - TimeSpan.FromSeconds(1));
        int before = _services.ResolvedExecutables.Count;
        AppStatus? status = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(1, before);
        Assert.Equal(2, _services.ResolvedExecutables.Count);
        Assert.Equal(1, _logger.Count("The game's files were not found yet"));
        Assert.Equal(1, _logger.Count("Game paths: log"));
        Assert.Equal(GameState.Playing, status?.Game.State);
    }

    /// <summary>
    /// Game paths that stay incomplete are resolved again at every retry interval until they are complete, after which they are no longer resolved.
    /// </summary>
    [Fact]
    public async Task IncompletePathsAreResolvedOverAndOverUntilTheyAreCompleteAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _services.Paths = new GamePaths() { GameDirectory = GameDirectory };
        _ = await TickAsync();

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _services.Paths = CompletePaths(_logPath);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(4, _services.ResolvedExecutables.Count);
    }

    /// <summary>
    /// After a retry the monitor waits for the full retry interval again, so ticks one second apart do not resolve the paths again.
    /// </summary>
    [Fact]
    public async Task IncompletePathsWaitTheRetryIntervalAgainAfterARetryAsync()
    {
        _services.Paths = new GamePaths() { GameDirectory = GameDirectory };
        _ = await TickAsync();
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(2, _services.ResolvedExecutables.Count);
    }

    /// <summary>
    /// Incomplete paths that do not change are logged only once, and without a warning that the game files were not found when part of the paths is known.
    /// </summary>
    [Fact]
    public async Task UnchangedIncompletePathsAreLoggedOnlyOnceAsync()
    {
        _services.Paths = new GamePaths() { LogPath = _logPath };

        for (int i = 0; i < 4; i++)
            _ = await TickAfterAsync(PathRetry);

        Assert.Equal(4, _services.ResolvedExecutables.Count);
        Assert.Equal(1, _logger.Count("Game paths: log"));
        Assert.Equal(0, _logger.Count("The game's files were not found yet"));
    }

    /// <summary>
    /// Paths that disappear after being known log the warning that the game files were not found, once, while being resolved again at each retry interval.
    /// </summary>
    [Fact]
    public async Task PathsThatDisappearLogThatTheGameFilesWereNotFoundAsync()
    {
        _services.Paths = new GamePaths() { LogPath = _logPath };
        _ = await TickAsync();
        _services.Paths = default;

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(1, _logger.Count("Game paths: log"));
        Assert.Equal(1, _logger.Count("The game's files were not found yet"));
        Assert.Contains(_logger.Entries, static (entry) => entry.Level is LogLevel.Warning);
    }

    /// <summary>
    /// When the game runs and no paths are found from the start, they are resolved at every retry interval, the not-found warning is logged only once and no paths are logged.
    /// </summary>
    [Fact]
    public async Task PathsMissingFromTheStartWhileTheGameRunsLogTheNotFoundWarningOnceAsync()
    {
        _services.Paths = default;

        for (int i = 0; i < 10; i++)
            _ = await TickAfterAsync(PathRetry);

        Assert.Equal(10, _services.ResolvedExecutables.Count);
        Assert.Equal(1, _logger.Count("The game's files were not found yet"));
        Assert.Equal(0, _logger.Count("Game paths: log"));
    }

    /// <summary>
    /// When no game runs and no paths are found, they are still resolved at every retry interval and the not-found warning is logged only once.
    /// </summary>
    [Fact]
    public async Task PathsMissingFromTheStartWithoutTheGameLogTheNotFoundWarningOnceAsync()
    {
        _services.Process = default;
        _services.Paths = default;

        for (int i = 0; i < 4; i++)
            _ = await TickAfterAsync(PathRetry);

        Assert.Equal(4, _services.ResolvedExecutables.Count);
        Assert.Equal(1, _logger.Count("The game's files were not found yet"));
        Assert.Equal(0, _logger.Count("Game paths: log"));
    }

    /// <summary>
    /// Paths found after being missing and then lost again log the not-found warning a second time and log the found paths once.
    /// </summary>
    [Fact]
    public async Task PathsFoundAfterBeingMissingAndLostAgainLogTheNotFoundWarningAgainAsync()
    {
        _services.Paths = default;
        _ = await TickAsync();
        _ = await TickAfterAsync(PathRetry);
        _services.Paths = new GamePaths() { LogPath = _logPath };
        _ = await TickAfterAsync(PathRetry);
        _services.Paths = default;
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(2, _logger.Count("The game's files were not found yet"));
        Assert.Equal(1, _logger.Count("Game paths: log"));
    }

    /// <summary>
    /// Complete paths are resolved only once and not again on later ticks, even a minute later.
    /// </summary>
    [Fact]
    public async Task CompletePathsAreNotResolvedAgainAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(TimeSpan.FromMinutes(1));

        Assert.Single(_services.ResolvedExecutables);
    }

    /// <summary>
    /// A log of a previous session is replaced by the current log when the paths are resolved again after the retry interval, so the state moves from starting to playing.
    /// </summary>
    [Fact]
    public async Task LogOfThePreviousSessionIsResolvedAgainAfterTheRetryIntervalAndTheCurrentLogIsReadAsync()
    {
        string oldLog = Path.Combine(_directory, "old.txt");
        WriteLog(oldLog, Line(Start.AddHours(-3), ReadyMessage), Start.AddHours(-3));
        _services.Paths = CompletePaths(oldLog);

        AppStatus? first = await TickAsync();
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        int before = _services.ResolvedExecutables.Count;
        _services.Paths = CompletePaths(_logPath);
        WriteLog(Line(Start.AddSeconds(4), ReadyMessage), Start.AddSeconds(5));
        AppStatus? switched = await TickAfterAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(GameState.Starting, first?.Game.State);
        Assert.Equal(1, before);
        Assert.Equal(2, _services.ResolvedExecutables.Count);
        Assert.NotNull(switched);
        Assert.Equal(GameState.Playing, switched.Value.Game.State);
    }

    /// <summary>
    /// The profile is read on the first tick with a running game and then again only after the 30-second profile interval.
    /// </summary>
    [Fact]
    public async Task ProfileIsReadOnTheFirstRunningTickAndAgainOnlyAfterTheIntervalAsync()
    {
        _ = await TickAsync();
        _ = await TickAfterAsync(ProfileRead - TimeSpan.FromSeconds(1));
        int before = _services.ProfileReads.Count;
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, before);
        Assert.Equal([ProfilePath, ProfilePath], _services.ProfileReads);
    }

    /// <summary>
    /// Once the game has stopped, the profile is read at each profile interval only until the game language is known, which then appears in the status.
    /// </summary>
    [Fact]
    public async Task ProfileIsReadWhileTheGameStopsOnlyUntilTheGameLanguageIsKnownAsync()
    {
        _ = await TickAsync();
        _services.Process = default;

        _ = await TickAfterAsync(ProfileRead);
        int stillUnknown = _services.ProfileReads.Count;
        _services.GameLanguageCode = "de";
        AppStatus? learned = await TickAfterAsync(ProfileRead);
        _ = await TickAfterAsync(ProfileRead);
        _ = await TickAfterAsync(ProfileRead);

        Assert.Equal(2, stillUnknown);
        Assert.Equal(3, _services.ProfileReads.Count);
        Assert.NotNull(learned);
        Assert.Equal("de", learned.Value.Language.Code);
    }

    /// <summary>
    /// Starting a new game process reads the profile at once instead of waiting for the interval and picks up the new game language.
    /// </summary>
    [Fact]
    public async Task NewGameStartReadsTheProfileAtOnceAsync()
    {
        _services.GameLanguageCode = "fr";
        _ = await TickAsync();
        _services.Process = default;
        _ = await TickAfterAsync(TimeSpan.FromSeconds(5));
        _services.GameLanguageCode = "de";
        _services.Process = Running(Start.AddSeconds(18));
        AppStatus? restarted = await TickAfterAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(2, _services.ProfileReads.Count);
        Assert.Equal("de", restarted?.Language.Code);
    }

    /// <summary>
    /// When the profile can no longer be read, the monitor keeps the game language it already knew.
    /// </summary>
    [Fact]
    public async Task UnreadableProfileKeepsTheKnownGameLanguageAsync()
    {
        _services.GameLanguageCode = "fr";
        _ = await TickAsync();
        _services.GameLanguageCode = null;
        _ = await TickAfterAsync(ProfileRead);

        Assert.Equal(2, _services.ProfileReads.Count);
        Assert.Equal("fr", _monitor.Status.Language.Code);
    }

    /// <summary>
    /// Changing the language in the settings is picked up on the next tick, which updates the status language, the presence text, the log and the loaded game texts.
    /// </summary>
    [Fact]
    public async Task SettingsLanguageChangeIsPickedUpOnTheNextTickAsync()
    {
        _services.Settings = new AppSettings() { Language = "en" };
        _services.GameLanguageCode = "fr";
        _ = await TickAsync();

        _services.Settings = new AppSettings() { Language = "de" };
        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal("de", status.Value.Language.Code);
        Assert.Equal("de", status.Value.PresenceState);
        Assert.Equal(1, _logger.Count("Language: de."));
        Assert.Equal(new LoadedTexts() { GameDirectory = GameDirectory, LanguageCode = "de", GameLanguageCode = "fr" }, _services.LoadedGameTexts[^1]);
        Assert.Equal(new LoadedTexts() { GameDirectory = GameDirectory, LanguageCode = "en", GameLanguageCode = "fr" }, _services.LoadedGameTexts[0]);
    }

    /// <summary>
    /// When the language setting follows the game, the language of the profile is used for the status, the log and the loaded game texts.
    /// </summary>
    [Fact]
    public async Task GameLanguageSettingFollowsTheLanguageOfTheProfileAsync()
    {
        _services.GameLanguageCode = "fr";

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal("fr", status.Value.Language.Code);
        Assert.Equal(1, _logger.Count("Language: fr."));
        Assert.Equal(new LoadedTexts() { GameDirectory = GameDirectory, LanguageCode = "fr", GameLanguageCode = "fr" }, _services.LoadedGameTexts[^1]);
    }

    /// <summary>
    /// When the game process is replaced by one with a later start time, the monitor resolves the paths again, logs the start again and returns to the starting state instead of keeping the old state.
    /// </summary>
    [Fact]
    public async Task ReplacedGameProcessResolvesPathsAgainAndDoesNotCarryTheOldStateOverAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? playing = await TickAsync();

        DateTimeOffset replacedAt = Start.AddHours(1);
        _services.Process = Running(replacedAt);
        _clock.Now = replacedAt.AddSeconds(10);
        SetWritten(_logPath, replacedAt.AddSeconds(5));
        AppStatus? restarted = await TickAsync();

        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.NotNull(restarted);
        Assert.Equal(GameState.Starting, restarted.Value.Game.State);
        Assert.Equal(2, _services.ResolvedExecutables.Count);
        Assert.Equal(2, _logger.Count("The game started"));
        Assert.Equal("Starting", LastUpdate()?.Details);
    }

    /// <summary>
    /// When the process is replaced, the log is read from its beginning again for the new process, and an unchanged state reports no new status.
    /// </summary>
    [Fact]
    public async Task ReplacedGameProcessReadsTheLogFromTheStartAgainAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _services.Process = Running(Start.AddSeconds(4));
        AppStatus? status = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(2, _logger.Count("Game log: 1 new event(s), restarted: False."));
        Assert.Equal(2, _services.ResolvedExecutables.Count);
        Assert.Equal(GameState.Playing, _monitor.Status.Game.State);
        Assert.Null(status);
    }

    /// <summary>
    /// Rewriting the log file with different content resets the state to starting, clears the game build and logs a restart.
    /// </summary>
    [Fact]
    public async Task RewrittenLogResetsTheStateAsync()
    {
        WriteLog(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? playing = await TickAsync();

        WriteLog(Line(Start.AddSeconds(8), UnrelatedMessage), Start.AddSeconds(9));
        AppStatus? reset = await TickAsync();

        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.Equal(40420, playing?.Game.GameBuild);
        Assert.NotNull(reset);
        Assert.Equal(GameState.Starting, reset.Value.Game.State);
        Assert.Null(reset.Value.Game.GameBuild);
        Assert.Equal(1, _logger.Count("Game log: 0 new event(s), restarted: True."));
    }

    /// <summary>
    /// A second mission announced in the same poll as the first mission's end replaces the mission number, which is logged as the new state.
    /// </summary>
    [Fact]
    public async Task MissionChangeWithinOnePollIsLoggedAsync()
    {
        const string Mission1 = "Campaign/mission: urbangames_campaign::/info.campaign/urbangames_campaign_mission_01::/info.mission";
        const string Mission2 = "Campaign/mission: urbangames_campaign::/info.campaign/urbangames_campaign_mission_02::/info.mission";
        WriteLog(Line(Start.AddSeconds(3), Mission1) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? first = await TickAsync();
        AppendLog(Line(Start.AddSeconds(7), Mission2) + Line(Start.AddSeconds(9), ReadyMessage), Start.AddSeconds(9));
        AppStatus? second = await TickAsync();

        Assert.Equal(1, first?.Game.MissionNumber);
        Assert.Equal(2, second?.Game.MissionNumber);
        Assert.Equal(1, _logger.Count("Game state: Mission, mission 2."));
    }

    /// <summary>
    /// When the log yields no usable line for two minutes, the state falls back to playing and the status marks the log fallback, with one warning for each game session.
    /// </summary>
    [Fact]
    public async Task NoUsableLogLineForTwoMinutesFallsBackToPlayingAndLogsOncePerGameSessionAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), UnrelatedMessage), Start.AddSeconds(5));
        AppStatus? starting = await TickAsync();

        _ = await TickAfterAsync(TimeSpan.FromSeconds(119));
        int beforeFallback = _logger.Count("The game log");
        AppStatus? fallback = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        int afterFallback = _logger.Count("The game log");

        DateTimeOffset replacedAt = Start.AddHours(1);
        _services.Process = Running(replacedAt);
        _clock.Now = replacedAt.AddSeconds(10);
        SetWritten(_logPath, replacedAt.AddSeconds(5));
        _ = await TickAsync();
        _ = await TickAfterAsync(TimeSpan.FromMinutes(2));

        Assert.Equal(GameState.Starting, starting?.Game.State);
        Assert.Equal(0, beforeFallback);
        Assert.NotNull(fallback);
        Assert.True(fallback.Value.Game.UsesLogFallback);
        Assert.Equal(GameState.Playing, fallback.Value.Game.State);
        Assert.Equal(1, afterFallback);
        Assert.Equal(2, _logger.Count("The game log"));
        Assert.Contains(_logger.Entries, static (entry) => (entry.Level is LogLevel.Warning) && entry.Message.Contains("gave no usable lines", StringComparison.Ordinal));
    }

    /// <summary>
    /// When the game stops, the monitor reports the not-running state, logs the stop once and clears the presence, and an unchanged tick afterwards reports no change.
    /// </summary>
    [Fact]
    public async Task GameStopsLogsItAndClearsThePresenceAsync()
    {
        WriteLog(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _services.Process = default;
        AppStatus? stopped = await TickAsync();
        AppStatus? again = await TickAsync();

        Assert.NotNull(stopped);
        Assert.Equal(GameState.NotRunning, stopped.Value.Game.State);
        Assert.Null(stopped.Value.PresenceDetails);
        Assert.Null(LastUpdate());
        Assert.Null(again);
        Assert.Equal(1, _logger.Count("The game stopped."));
    }

    /// <summary>
    /// An exception thrown by a dependency makes the tick return null and log one error with that exception, and the next tick works normally.
    /// </summary>
    [Fact]
    public async Task DependencyThrowsReturnsNullLogsTheFailureAndTheNextTickWorksAsync()
    {
        InvalidOperationException failure = new("boom");
        _services.CheckException = failure;

        AppStatus? failed = await TickAsync();
        _services.CheckException = null;
        _services.IsConnected = true;
        AppStatus? recovered = await TickAsync();

        Assert.Null(failed);
        LoggedEntry entry = Assert.Single(_logger.Entries, static (logged) => logged.Level is LogLevel.Error);
        Assert.Equal("A monitor tick failed.", entry.Message);
        Assert.Same(failure, entry.Exception);
        Assert.NotNull(recovered);
        Assert.True(recovered.Value.DiscordConnected);
        Assert.Equal(1, _logger.Count("A monitor tick failed."));
    }

    /// <summary>
    /// A tick with an already cancelled token throws an operation-cancelled exception and does not log a failure.
    /// </summary>
    [Fact]
    public async Task CancelledTokenPropagatesTheCancellationAsync()
    {
        _services.Process = default;
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _monitor.TickAsync(cancellation.Token));

        Assert.Equal(0, _logger.Count("A monitor tick failed."));
    }

    /// <summary>
    /// An operation-cancelled exception thrown while the token is not cancelled makes the tick return null and is logged as a failed tick like any other error.
    /// </summary>
    [Fact]
    public async Task CancellationWithoutACancelledTokenIsLoggedLikeAnyOtherFailureAsync()
    {
        _services.UpdateException = new OperationCanceledException();

        AppStatus? status = await TickAsync();

        Assert.Null(status);
        Assert.Equal(1, _logger.Count("A monitor tick failed."));
    }
}
