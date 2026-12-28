using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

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
    private readonly string _directory = Path.Join(Path.GetTempPath(), "tf3drpc-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _logPath;
    private readonly FakeClock _stubClock = new(Start.AddSeconds(10));
    private readonly FakeMonitorServices _mockServices = new();
    private readonly FakeLogger<GameMonitor> _mockLogger = new();
    private readonly GameMonitor _monitor;

    /// <summary>
    /// Creates a unique temporary folder named with the prefix "tf3drpc-tests-", points the log path at a "stdout.txt" in it that the tests write themselves, configures a running game process with complete paths and builds the monitor on the fake services, a settable clock and a recording logger.
    /// </summary>
    public GameMonitorTests()
    {
        Directory.CreateDirectory(_directory);
        _logPath = Path.Join(_directory, "stdout.txt");
        _mockServices.Process = Running(in Start);
        _mockServices.Paths = CompletePaths(_logPath);
        _monitor = new GameMonitor(_mockServices, _mockServices, _mockServices, _mockServices, _mockServices, _mockServices, _stubClock, _mockLogger);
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

    private async Task WriteLogAsync(string content, DateTimeOffset written)
        => await WriteLogAsync(_logPath, content, written);

    private static async Task WriteLogAsync(string path, string content, DateTimeOffset written)
    {
        await File.WriteAllTextAsync(path, content, TestContext.Current.CancellationToken);
        SetWritten(path, in written);
    }

    private async Task AppendLogAsync(string content, DateTimeOffset written)
    {
        await File.AppendAllTextAsync(_logPath, content, TestContext.Current.CancellationToken);
        SetWritten(_logPath, in written);
    }

    private async Task<AppStatus?> TickAsync()
        => await _monitor.TickAsync(TestContext.Current.CancellationToken);

    private async Task TickRepeatedlyAfterAsync(TimeSpan elapsed, int times)
    {
        for (int i = 0; i < times; i++)
        {
            _ = await TickAfterAsync(elapsed);
        }
    }

    private async Task<AppStatus?> TickAfterAsync(TimeSpan elapsed)
    {
        _stubClock.Advance(elapsed);

        return await TickAsync();
    }

    private int CountMessages(string start)
        => _mockLogger.Collector.GetSnapshot().Count(record => record.Message.StartsWith(start, StringComparison.Ordinal));

    private PresenceContent? LastUpdate()
        => _mockServices.Updates[^1];

    /// <summary>
    /// When no game is running, a tick clears the presence and reports no status change, and a second identical tick again reports no change while the monitor stays in the not-running state.
    /// </summary>
    [Fact]
    public async Task NoGameClearsThePresenceAndTheSecondIdenticalTickReportsNoChangeAsync()
    {
        _mockServices.Process = default;

        AppStatus? first = await TickAsync();
        AppStatus? second = await TickAsync();

        Assert.Null(first);
        Assert.Null(second);
        Assert.Equal(GameState.NotRunning, _monitor.Status.Game.State);
        Assert.Equal([null, null], _mockServices.Updates);
        Assert.Equal([null], _mockServices.ResolvedExecutables);
        Assert.Equal(0, CountMessages("The game started"));
    }

    /// <summary>
    /// A change in the Discord connection state is returned in the status of the tick, logged once, and not reported again by an unchanged tick.
    /// </summary>
    [Fact]
    public async Task DiscordConnectionChangeShowsInTheReturnedStatusAndIsLoggedAsync()
    {
        _mockServices.Process = default;
        _mockServices.IsConnected = true;

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.True(status.Value.DiscordConnected);
        Assert.Equal(status.Value, _monitor.Status);
        Assert.Equal(1, CountMessages("Discord connection: True."));
        Assert.Null(await TickAsync());
    }

    /// <summary>
    /// When the game starts, the monitor resolves the paths once, reads the log from its beginning and publishes the playing state with the game build, the presence texts and the matching log messages.
    /// </summary>
    [Fact]
    public async Task GameStartsResolvesPathsReadsTheLogFromTheStartAndPublishesTheStateAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(3), MainMenuMessage) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal(GameState.Playing, status.Value.Game.State);
        Assert.Equal(40420, status.Value.Game.GameBuild);
        Assert.Equal("Playing", status.Value.PresenceDetails);
        Assert.Equal("en", status.Value.PresenceState);
        Assert.Equal("Playing", LastUpdate()?.Details);
        Assert.Equal([ExecutablePath], _mockServices.ResolvedExecutables);
        Assert.Equal(1, CountMessages($"The game started. Executable: {ExecutablePath}."));
        Assert.Equal(1, CountMessages("Game paths: log"));
        Assert.Equal(1, CountMessages("Game log: 4 new event(s), restarted: False."));
        Assert.Equal(1, CountMessages("Game state: Playing"));
        Assert.Equal(1, CountMessages("Game build: 40420."));
    }

    /// <summary>
    /// New lines appended to the log are read on the next tick and change the state to loading, while a tick without new lines reports no change.
    /// </summary>
    [Fact]
    public async Task NewLogLinesAreReadOnTheNextTickAndAnUnchangedTickReportsNoChangeAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        AppStatus? unchanged = await TickAsync();
        await AppendLogAsync(Line(Start.AddSeconds(8), LoadingMessage), Start.AddSeconds(8));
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
        await WriteLogAsync(Line(Start.AddHours(-1), ReadyMessage), Start.AddSeconds(5));

        AppStatus? old = await TickAsync();
        await AppendLogAsync(Line(Start.AddSeconds(3), MainMenuMessage), Start.AddSeconds(6));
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
        await WriteLogAsync(Line(Start.AddHours(-1), ReadyMessage), Start.AddMinutes(-30));

        AppStatus? status = await TickAsync();

        Assert.Equal(GameState.Starting, status?.Game.State);
        Assert.Equal(0, CountMessages("Game log:"));
    }

    /// <summary>
    /// A game build that has not changed is logged only once even though the state changes from main menu to playing.
    /// </summary>
    [Fact]
    public async Task UnchangedGameBuildIsLoggedOnlyOnceAcrossStateChangesAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(3), MainMenuMessage), Start.AddSeconds(3));

        AppStatus? menu = await TickAsync();
        await AppendLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(6));
        AppStatus? playing = await TickAsync();

        Assert.Equal(GameState.MainMenu, menu?.Game.State);
        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.Equal(40420, playing?.Game.GameBuild);
        Assert.Equal(1, CountMessages("Game build: 40420."));
    }

    /// <summary>
    /// When the presence builder produces nothing, the playing state clears the presence and the status carries no presence details.
    /// </summary>
    [Fact]
    public async Task PresenceBuilderSaysNothingClearsThePresenceWhileTheGameRunsAsync()
    {
        _mockServices.BuildsPresence = false;
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));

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
        _mockServices.Paths = new GamePaths() { GameDirectory = GameDirectory };
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();
        _mockServices.Paths = CompletePaths(_logPath);

        _ = await TickAfterAsync(PathRetry - TimeSpan.FromSeconds(1));
        int before = _mockServices.ResolvedExecutables.Count;
        AppStatus? status = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(1, before);
        Assert.Equal(2, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(1, CountMessages("The game's files were not found yet"));
        Assert.Equal(1, CountMessages("Game paths: log"));
        Assert.Equal(GameState.Playing, status?.Game.State);
    }

    /// <summary>
    /// Game paths that stay incomplete are resolved again at every retry interval until they are complete, after which they are no longer resolved.
    /// </summary>
    [Fact]
    public async Task IncompletePathsAreResolvedOverAndOverUntilTheyAreCompleteAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _mockServices.Paths = new GamePaths() { GameDirectory = GameDirectory };
        _ = await TickAsync();

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _mockServices.Paths = CompletePaths(_logPath);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(4, _mockServices.ResolvedExecutables.Count);
    }

    /// <summary>
    /// After a retry the monitor waits for the full retry interval again, so ticks one second apart do not resolve the paths again.
    /// </summary>
    [Fact]
    public async Task IncompletePathsWaitTheRetryIntervalAgainAfterARetryAsync()
    {
        _mockServices.Paths = new GamePaths() { GameDirectory = GameDirectory };
        _ = await TickAsync();
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(2, _mockServices.ResolvedExecutables.Count);
    }

    /// <summary>
    /// Incomplete paths that do not change are logged only once, and without a warning that the game files were not found when part of the paths is known.
    /// </summary>
    [Fact]
    public async Task UnchangedIncompletePathsAreLoggedOnlyOnceAsync()
    {
        _mockServices.Paths = new GamePaths() { LogPath = _logPath };

        await TickRepeatedlyAfterAsync(PathRetry, 4);

        Assert.Equal(4, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(1, CountMessages("Game paths: log"));
        Assert.Equal(0, CountMessages("The game's files were not found yet"));
    }

    /// <summary>
    /// Paths that disappear after being known log the warning that the game files were not found, once, while being resolved again at each retry interval.
    /// </summary>
    [Fact]
    public async Task PathsThatDisappearLogThatTheGameFilesWereNotFoundAsync()
    {
        _mockServices.Paths = new GamePaths() { LogPath = _logPath };
        _ = await TickAsync();
        _mockServices.Paths = default;

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(1, CountMessages("Game paths: log"));
        Assert.Equal(1, CountMessages("The game's files were not found yet"));
        Assert.Contains(_mockLogger.Collector.GetSnapshot(), static (entry) => entry.Level is LogLevel.Warning);
    }

    /// <summary>
    /// When the game runs and no paths are found from the start, they are resolved at every retry interval, the not-found warning is logged only once and no paths are logged.
    /// </summary>
    [Fact]
    public async Task PathsMissingFromTheStartWhileTheGameRunsLogTheNotFoundWarningOnceAsync()
    {
        _mockServices.Paths = default;

        await TickRepeatedlyAfterAsync(PathRetry, 10);

        Assert.Equal(10, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(1, CountMessages("The game's files were not found yet"));
        Assert.Equal(0, CountMessages("Game paths: log"));
    }

    /// <summary>
    /// When no game runs and no paths are found, they are still resolved at every retry interval and the not-found warning is logged only once.
    /// </summary>
    [Fact]
    public async Task PathsMissingFromTheStartWithoutTheGameLogTheNotFoundWarningOnceAsync()
    {
        _mockServices.Process = default;
        _mockServices.Paths = default;

        await TickRepeatedlyAfterAsync(PathRetry, 4);

        Assert.Equal(4, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(1, CountMessages("The game's files were not found yet"));
        Assert.Equal(0, CountMessages("Game paths: log"));
    }

    /// <summary>
    /// Paths found after being missing and then lost again log the not-found warning a second time and log the found paths once.
    /// </summary>
    [Fact]
    public async Task PathsFoundAfterBeingMissingAndLostAgainLogTheNotFoundWarningAgainAsync()
    {
        _mockServices.Paths = default;
        _ = await TickAsync();
        _ = await TickAfterAsync(PathRetry);
        _mockServices.Paths = new GamePaths() { LogPath = _logPath };
        _ = await TickAfterAsync(PathRetry);
        _mockServices.Paths = default;
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);

        Assert.Equal(2, CountMessages("The game's files were not found yet"));
        Assert.Equal(1, CountMessages("Game paths: log"));
    }

    /// <summary>
    /// Complete paths are resolved only once and not again on later ticks, even a minute later.
    /// </summary>
    [Fact]
    public async Task CompletePathsAreNotResolvedAgainAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(PathRetry);
        _ = await TickAfterAsync(TimeSpan.FromMinutes(1));

        Assert.Single(_mockServices.ResolvedExecutables);
    }

    /// <summary>
    /// A log of a previous session is replaced by the current log when the paths are resolved again after the retry interval, so the state moves from starting to playing.
    /// </summary>
    [Fact]
    public async Task LogOfThePreviousSessionIsResolvedAgainAfterTheRetryIntervalAndTheCurrentLogIsReadAsync()
    {
        string oldLog = Path.Join(_directory, "old.txt");
        await WriteLogAsync(oldLog, Line(Start.AddHours(-3), ReadyMessage), Start.AddHours(-3));
        _mockServices.Paths = CompletePaths(oldLog);

        AppStatus? first = await TickAsync();
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        int before = _mockServices.ResolvedExecutables.Count;
        _mockServices.Paths = CompletePaths(_logPath);
        await WriteLogAsync(Line(Start.AddSeconds(4), ReadyMessage), Start.AddSeconds(5));
        AppStatus? switched = await TickAfterAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(GameState.Starting, first?.Game.State);
        Assert.Equal(1, before);
        Assert.Equal(2, _mockServices.ResolvedExecutables.Count);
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
        int before = _mockServices.ProfileReads.Count;
        _ = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, before);
        Assert.Equal([ProfilePath, ProfilePath], _mockServices.ProfileReads);
    }

    /// <summary>
    /// Once the game has stopped, the profile is read at each profile interval only until the game language is known, which then appears in the status.
    /// </summary>
    [Fact]
    public async Task ProfileIsReadWhileTheGameStopsOnlyUntilTheGameLanguageIsKnownAsync()
    {
        _ = await TickAsync();
        _mockServices.Process = default;

        _ = await TickAfterAsync(ProfileRead);
        int stillUnknown = _mockServices.ProfileReads.Count;
        _mockServices.GameLanguageCode = "de";
        AppStatus? learned = await TickAfterAsync(ProfileRead);
        _ = await TickAfterAsync(ProfileRead);
        _ = await TickAfterAsync(ProfileRead);

        Assert.Equal(2, stillUnknown);
        Assert.Equal(3, _mockServices.ProfileReads.Count);
        Assert.NotNull(learned);
        Assert.Equal("de", learned.Value.Language.Code);
    }

    /// <summary>
    /// Starting a new game process reads the profile at once instead of waiting for the interval and picks up the new game language.
    /// </summary>
    [Fact]
    public async Task NewGameStartReadsTheProfileAtOnceAsync()
    {
        _mockServices.GameLanguageCode = "fr";
        _ = await TickAsync();
        _mockServices.Process = default;
        _ = await TickAfterAsync(TimeSpan.FromSeconds(5));
        _mockServices.GameLanguageCode = "de";
        _mockServices.Process = Running(Start.AddSeconds(18));
        AppStatus? restarted = await TickAfterAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(2, _mockServices.ProfileReads.Count);
        Assert.Equal("de", restarted?.Language.Code);
    }

    /// <summary>
    /// When the profile can no longer be read, the monitor keeps the game language it already knew.
    /// </summary>
    [Fact]
    public async Task UnreadableProfileKeepsTheKnownGameLanguageAsync()
    {
        _mockServices.GameLanguageCode = "fr";
        _ = await TickAsync();
        _mockServices.GameLanguageCode = null;
        _ = await TickAfterAsync(ProfileRead);

        Assert.Equal(2, _mockServices.ProfileReads.Count);
        Assert.Equal("fr", _monitor.Status.Language.Code);
    }

    /// <summary>
    /// Changing the language in the settings is picked up on the next tick, which updates the status language, the presence text, the log and the loaded game texts.
    /// </summary>
    [Fact]
    public async Task SettingsLanguageChangeIsPickedUpOnTheNextTickAsync()
    {
        _mockServices.Settings = new AppSettings() { Language = "en" };
        _mockServices.GameLanguageCode = "fr";
        _ = await TickAsync();

        _mockServices.Settings = new AppSettings() { Language = "de" };
        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal("de", status.Value.Language.Code);
        Assert.Equal("de", status.Value.PresenceState);
        Assert.Equal(1, CountMessages("Language: de."));
        LoadedTexts german = new() { GameDirectory = GameDirectory, LanguageCode = "de", GameLanguageCode = "fr" };
        LoadedTexts english = new() { GameDirectory = GameDirectory, LanguageCode = "en", GameLanguageCode = "fr" };
        Assert.Equal(german, _mockServices.LoadedGameTexts[^1]);
        Assert.Equal(english, _mockServices.LoadedGameTexts[0]);
    }

    /// <summary>
    /// When the language setting follows the game, the language of the profile is used for the status, the log and the loaded game texts.
    /// </summary>
    [Fact]
    public async Task GameLanguageSettingFollowsTheLanguageOfTheProfileAsync()
    {
        _mockServices.GameLanguageCode = "fr";

        AppStatus? status = await TickAsync();

        Assert.NotNull(status);
        Assert.Equal("fr", status.Value.Language.Code);
        Assert.Equal(1, CountMessages("Language: fr."));
        LoadedTexts french = new() { GameDirectory = GameDirectory, LanguageCode = "fr", GameLanguageCode = "fr" };
        Assert.Equal(french, _mockServices.LoadedGameTexts[^1]);
    }

    /// <summary>
    /// When the game process is replaced by one with a later start time, the monitor resolves the paths again, logs the start again and returns to the starting state instead of keeping the old state.
    /// </summary>
    [Fact]
    public async Task ReplacedGameProcessResolvesPathsAgainAndDoesNotCarryTheOldStateOverAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? playing = await TickAsync();

        DateTimeOffset replacedAt = Start.AddHours(1);
        _mockServices.Process = Running(in replacedAt);
        _stubClock.SetUtcNow(replacedAt.AddSeconds(10));
        SetWritten(_logPath, replacedAt.AddSeconds(5));
        AppStatus? restarted = await TickAsync();

        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.NotNull(restarted);
        Assert.Equal(GameState.Starting, restarted.Value.Game.State);
        Assert.Equal(2, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(2, CountMessages("The game started"));
        Assert.Equal("Starting", LastUpdate()?.Details);
    }

    /// <summary>
    /// When the process is replaced, the log is read from its beginning again for the new process, and an unchanged state reports no new status.
    /// </summary>
    [Fact]
    public async Task ReplacedGameProcessReadsTheLogFromTheStartAgainAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _mockServices.Process = Running(Start.AddSeconds(4));
        AppStatus? status = await TickAfterAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(2, CountMessages("Game log: 1 new event(s), restarted: False."));
        Assert.Equal(2, _mockServices.ResolvedExecutables.Count);
        Assert.Equal(GameState.Playing, _monitor.Status.Game.State);
        Assert.Null(status);
    }

    /// <summary>
    /// Rewriting the log file with different content resets the state to starting, clears the game build and logs a restart.
    /// </summary>
    [Fact]
    public async Task RewrittenLogResetsTheStateAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(1), StartupMessage) + Line(Start.AddSeconds(2), BuildMessage) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? playing = await TickAsync();

        await WriteLogAsync(Line(Start.AddSeconds(8), UnrelatedMessage), Start.AddSeconds(9));
        AppStatus? reset = await TickAsync();

        Assert.Equal(GameState.Playing, playing?.Game.State);
        Assert.Equal(40420, playing?.Game.GameBuild);
        Assert.NotNull(reset);
        Assert.Equal(GameState.Starting, reset.Value.Game.State);
        Assert.Null(reset.Value.Game.GameBuild);
        Assert.Equal(1, CountMessages("Game log: 0 new event(s), restarted: True."));
    }

    /// <summary>
    /// A second mission announced in the same poll as the first mission's end replaces the mission number, which is logged as the new state.
    /// </summary>
    [Fact]
    public async Task MissionChangeWithinOnePollIsLoggedAsync()
    {
        const string Mission1 = "Campaign/mission: urbangames_campaign::/info.campaign/urbangames_campaign_mission_01::/info.mission";
        const string Mission2 = "Campaign/mission: urbangames_campaign::/info.campaign/urbangames_campaign_mission_02::/info.mission";
        await WriteLogAsync(Line(Start.AddSeconds(3), Mission1) + Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        AppStatus? first = await TickAsync();
        await AppendLogAsync(Line(Start.AddSeconds(7), Mission2) + Line(Start.AddSeconds(9), ReadyMessage), Start.AddSeconds(9));
        AppStatus? second = await TickAsync();

        Assert.Equal(1, first?.Game.MissionNumber);
        Assert.Equal(2, second?.Game.MissionNumber);
        Assert.Equal(1, CountMessages("Game state: Mission, mission 2."));
    }

    /// <summary>
    /// When the log yields no usable line for two minutes, the state falls back to playing and the status marks the log fallback, with one warning for each game session.
    /// </summary>
    [Fact]
    public async Task NoUsableLogLineForTwoMinutesFallsBackToPlayingAndLogsOncePerGameSessionAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), UnrelatedMessage), Start.AddSeconds(5));
        AppStatus? starting = await TickAsync();

        _ = await TickAfterAsync(TimeSpan.FromSeconds(119));
        int beforeFallback = CountMessages("The game log");
        AppStatus? fallback = await TickAfterAsync(TimeSpan.FromSeconds(1));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        _ = await TickAfterAsync(TimeSpan.FromSeconds(10));
        int afterFallback = CountMessages("The game log");

        DateTimeOffset replacedAt = Start.AddHours(1);
        _mockServices.Process = Running(in replacedAt);
        _stubClock.SetUtcNow(replacedAt.AddSeconds(10));
        SetWritten(_logPath, replacedAt.AddSeconds(5));
        _ = await TickAsync();
        _ = await TickAfterAsync(TimeSpan.FromMinutes(2));

        Assert.Equal(GameState.Starting, starting?.Game.State);
        Assert.Equal(0, beforeFallback);
        Assert.NotNull(fallback);
        Assert.True(fallback.Value.Game.UsesLogFallback);
        Assert.Equal(GameState.Playing, fallback.Value.Game.State);
        Assert.Equal(1, afterFallback);
        Assert.Equal(2, CountMessages("The game log"));
        Assert.Contains(_mockLogger.Collector.GetSnapshot(), static (entry) => (entry.Level is LogLevel.Warning) && entry.Message.Contains("gave no usable lines", StringComparison.Ordinal));
    }

    /// <summary>
    /// When the game stops, the monitor reports the not-running state, logs the stop once and clears the presence, and an unchanged tick afterwards reports no change.
    /// </summary>
    [Fact]
    public async Task GameStopsLogsItAndClearsThePresenceAsync()
    {
        await WriteLogAsync(Line(Start.AddSeconds(5), ReadyMessage), Start.AddSeconds(5));
        _ = await TickAsync();

        _mockServices.Process = default;
        AppStatus? stopped = await TickAsync();
        AppStatus? again = await TickAsync();

        Assert.NotNull(stopped);
        Assert.Equal(GameState.NotRunning, stopped.Value.Game.State);
        Assert.Null(stopped.Value.PresenceDetails);
        Assert.Null(LastUpdate());
        Assert.Null(again);
        Assert.Equal(1, CountMessages("The game stopped."));
    }

    /// <summary>
    /// An exception thrown by a dependency makes the tick return null and log one error with that exception, and the next tick works normally.
    /// </summary>
    [Fact]
    public async Task DependencyThrowsReturnsNullLogsTheFailureAndTheNextTickWorksAsync()
    {
        InvalidOperationException failure = new("boom");
        _mockServices.CheckException = failure;

        AppStatus? failed = await TickAsync();
        _mockServices.CheckException = null;
        _mockServices.IsConnected = true;
        AppStatus? recovered = await TickAsync();

        Assert.Null(failed);
        FakeLogRecord entry = Assert.Single(_mockLogger.Collector.GetSnapshot(), static (logged) => logged.Level is LogLevel.Error);
        Assert.Equal("A monitor tick failed.", entry.Message);
        Assert.Same(failure, entry.Exception);
        Assert.NotNull(recovered);
        Assert.True(recovered.Value.DiscordConnected);
        Assert.Equal(1, CountMessages("A monitor tick failed."));
    }

    /// <summary>
    /// A tick with an already cancelled token throws an operation-cancelled exception and does not log a failure.
    /// </summary>
    [Fact]
    public async Task CancelledTokenPropagatesTheCancellationAsync()
    {
        _mockServices.Process = default;
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await _monitor.TickAsync(cancellation.Token));

        Assert.Equal(0, CountMessages("A monitor tick failed."));
    }

    /// <summary>
    /// An operation-cancelled exception thrown while the token is not cancelled makes the tick return null and is logged as a failed tick like any other error.
    /// </summary>
    [Fact]
    public async Task CancellationWithoutACancelledTokenIsLoggedLikeAnyOtherFailureAsync()
    {
        _mockServices.UpdateException = new OperationCanceledException();

        AppStatus? status = await TickAsync();

        Assert.Null(status);
        Assert.Equal(1, CountMessages("A monitor tick failed."));
    }
}
