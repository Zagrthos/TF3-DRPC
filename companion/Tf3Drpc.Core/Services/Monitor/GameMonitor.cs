using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Logging.General;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.Game;
using Tf3Drpc.Core.Services.GameLog;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.GameLog;
using Tf3Drpc.Core.Structs.Monitor;
using Tf3Drpc.Core.Structs.Presence;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Runs one tick of the monitor: process check, log, language, presence, Discord; call it from one loop only.
/// </summary>
/// <param name="processSource">Tells whether the game runs.</param>
/// <param name="pathResolver">Finds the paths of the game.</param>
/// <param name="settingsSource">Gives the current settings.</param>
/// <param name="languageResolver">Resolves the language and loads the game's texts.</param>
/// <param name="presenceBuilder">Builds the presence from the game state.</param>
/// <param name="presenceSink">Receives the presence.</param>
/// <param name="timeProvider">The clock of the monitor.</param>
/// <param name="logger">The log of the monitor.</param>
internal sealed class GameMonitor
(
    IGameProcessSource processSource,
    IGamePathResolver pathResolver,
    ISettingsSource settingsSource,
    ILanguageResolver languageResolver,
    IPresenceBuilder presenceBuilder,
    IPresenceSink presenceSink,
    TimeProvider timeProvider,
    ILogger<GameMonitor> logger
)
{
    private readonly IGameProcessSource _processSource = processSource;
    private readonly IGamePathResolver _pathResolver = pathResolver;
    private readonly ISettingsSource _settingsSource = settingsSource;
    private readonly ILanguageResolver _languageResolver = languageResolver;
    private readonly IPresenceBuilder _presenceBuilder = presenceBuilder;
    private readonly IPresenceSink _presenceSink = presenceSink;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<GameMonitor> _logger = logger;
    private readonly GameProcessTracker _processTracker = new();
    private readonly GameLogReader _logReader = new(timeProvider);
    private readonly GameStateMachine _stateMachine = new(timeProvider);
    private GamePaths _paths;
    private long? _pathAttemptTimestamp;
    private long? _profileReadTimestamp;
    private bool _fallbackLogged;
    private bool _pathsNotFoundLogged;
    private string? _gameLanguageCode;
    private LanguageInfo _language = LanguageCatalog.Resolve(LanguageConstants.DefaultCode, gameLanguageCode: null);
    private StatusHolder _statusHolder = new(new AppStatus() { Language = LanguageCatalog.Resolve(LanguageConstants.DefaultCode, gameLanguageCode: null) });

    #region Public API

    /// <summary>
    /// The status as of the last tick; safe to read from another thread.
    /// </summary>
    public AppStatus Status
        => Volatile.Read(ref _statusHolder).Value;

    /// <summary>
    /// Runs one tick; returns the new status if it changed, otherwise <see langword="null"/>. A failing tick is logged and returns <see langword="null"/>; only cancellation is thrown.
    /// </summary>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failing tick must never end the loop.")]
    public async Task<AppStatus?> TickAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await RunTickAsync(cancellationToken);
        }
        catch (Exception exception) when (!((exception is OperationCanceledException) && cancellationToken.IsCancellationRequested))
        {
            _logger.MonitorTickFailed(exception);

            return null;
        }
    }

    #endregion Public API

    #region Tick

    private async Task<AppStatus?> RunTickAsync(CancellationToken cancellationToken)
    {
        GameProcessInfo process = _processSource.Check();
        _stateMachine.SetProcessRunning(process.IsRunning, process.StartTime);
        HandleProcessChange(process);
        EnsurePaths(process);

        if (process.IsRunning)
            await PollLogAsync(process.StartTime, cancellationToken);

        UpdateLanguage(process.IsRunning);

        GameStateSnapshot snapshot = _stateMachine.GetSnapshot();

        if (snapshot.UsesLogFallback && !_fallbackLogged)
        {
            _fallbackLogged = true;
            _logger.GameLogUnusable(PathUtils.ForLog(_paths.LogPath));
        }

        PresenceContent? desired = (_presenceBuilder.TryBuild(snapshot, _language, out PresenceContent content)) ? content : null;
        await _presenceSink.UpdateAsync(desired, cancellationToken);

        return Publish(snapshot, desired);
    }

    private void HandleProcessChange(in GameProcessInfo process)
    {
        bool wasRunning = _processTracker.IsRunning;

        if (_processTracker.Update(process.IsRunning, process.StartTime))
        {
            _logger.GameStarted(PathUtils.ForLog(process.ExecutablePath));
            _paths = _pathResolver.ResolveGamePaths(process.ExecutablePath);
            _pathAttemptTimestamp = _timeProvider.GetTimestamp();
            _profileReadTimestamp = null;
            _fallbackLogged = false;
            _logReader.Restart();
            LogPaths(isChange: true);
        }
        else if (!process.IsRunning && wasRunning)
        {
            _logger.GameStopped();
        }
    }

    private bool IsDue(long? timestamp, in TimeSpan interval)
        => (timestamp is not long start) || (_timeProvider.GetElapsedTime(start) >= interval);

    private void EnsurePaths(in GameProcessInfo process)
    {
        if (!IsDue(_pathAttemptTimestamp, MonitorConstants.PathRetryInterval))
            return;

        // A log older than the process is another account's; look again until the right one shows up.
        bool wrongLog = process.IsRunning && (_paths.LogPath is not null) && _logReader.IsPreviousSession(_paths.LogPath, process.StartTime);

        if (_paths.IsComplete && !wrongLog)
            return;

        GamePaths resolved = _pathResolver.ResolveGamePaths(process.ExecutablePath);
        _pathAttemptTimestamp = _timeProvider.GetTimestamp();

        bool changed = resolved != _paths;
        _paths = resolved;
        LogPaths(changed);
    }

    // The not-found warning comes once per lost log path, not on every retry; a found log path re-arms it.
    private void LogPaths(bool isChange)
    {
        if (_paths.LogPath is null)
        {
            if (_pathsNotFoundLogged)
                return;

            _pathsNotFoundLogged = true;
            _logger.GamePathsNotFound();

            return;
        }

        _pathsNotFoundLogged = false;

        if (isChange)
            _logger.GamePathsResolved(PathUtils.ForLog(_paths.LogPath), PathUtils.ForLog(_paths.ProfilePath), PathUtils.ForLog(_paths.GameDirectory));
    }

    private async Task PollLogAsync(DateTimeOffset? startedAt, CancellationToken cancellationToken)
    {
        if (_paths.LogPath is null)
            return;

        GameLogPollResult result = await _logReader.PollAsync(_paths.LogPath, startedAt, cancellationToken);

        if (result.Restarted)
            _stateMachine.Reset();

        for (int i = 0; i < result.Events.Count; i++)
        {
            TimedGameLogEvent timed = result.Events[i];
            _stateMachine.Apply(timed.GameEvent, timed.Timestamp);
        }

        if (!result.Restarted && (result.Events.Count is 0))
            return;

        _logger.GameLogPolled(result.Events.Count, result.Restarted);
    }

    #endregion Tick

    #region Language and status

    private void UpdateLanguage(bool running)
    {
        bool profileDue = IsDue(_profileReadTimestamp, MonitorConstants.ProfileReadInterval) && (running || (_gameLanguageCode is null));

        if (profileDue && (_paths.ProfilePath is not null))
        {
            _profileReadTimestamp = _timeProvider.GetTimestamp();
            _gameLanguageCode = _languageResolver.ReadGameLanguageCode(_paths.ProfilePath) ?? _gameLanguageCode;
        }

        LanguageInfo resolved = _languageResolver.Resolve(_settingsSource.Current.Language, _gameLanguageCode);
        LanguageInfo gameLanguage = _languageResolver.Resolve(LanguageConstants.GameSetting, _gameLanguageCode);

        if (!Equals(resolved, _language))
        {
            _language = resolved;
            _logger.LanguageChanged(resolved.Code);
        }

        _languageResolver.LoadGameTexts(_paths.GameDirectory, _language, gameLanguage);
    }

    private AppStatus? Publish(in GameStateSnapshot snapshot, PresenceContent? desired)
    {
        AppStatus previous = Status;
        AppStatus status = new()
        {
            Game = snapshot,
            DiscordConnected = _presenceSink.IsConnected,
            Language = _language,
            PresenceDetails = desired?.Details,
            PresenceState = desired?.State
        };

        if (status == previous)
            return null;

        if ((status.Game.State != previous.Game.State) || (status.Game.MissionNumber != previous.Game.MissionNumber))
            _logger.GameStateChanged(status.Game.State, status.Game.MissionNumber);

        if ((status.Game.GameBuild is int build) && (status.Game.GameBuild != previous.Game.GameBuild))
            _logger.GameBuildDetected(build);

        if (status.DiscordConnected != previous.DiscordConnected)
            _logger.DiscordConnectionChanged(status.DiscordConnected);

        Volatile.Write(ref _statusHolder, new StatusHolder(status));

        return status;
    }

    #endregion Language and status

    /// <summary>
    /// Publishes the status struct as one reference, so a reader on another thread never sees a torn value.
    /// </summary>
    private sealed class StatusHolder(AppStatus value)
    {
        public AppStatus Value { get; } = value;
    }
}
