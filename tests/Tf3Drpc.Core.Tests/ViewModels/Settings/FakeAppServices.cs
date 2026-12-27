using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.Messaging;

using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Messages.Settings;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.General;
using Tf3Drpc.Core.Structs.Monitor;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Tests.ViewModels.Settings;

/// <summary>
/// Stands in for the services behind the settings window. Records what the window changes. The test runs on the main thread, except inside <see cref="RunOnOtherThread"/>.
/// </summary>
internal sealed class FakeAppServices(IMessenger messenger) : ISettingsService, ITranslationService, IMonitorService, IPathService, IAppLifecycleService, IPresenceService, IMainThreadService, ILinkService, IScreenReaderService
{
    private readonly IMessenger _messenger = messenger;
    private readonly Queue<Action> _posted = [];
    private bool _isOtherThread;

    public event EventHandler? Exiting;
    public event EventHandler? WindowShown;

    public AppSettings Current { get; set; } = new();
    public List<string> Changes { get; } = [];

    public bool CanSave
        => IsDataWritable;

    public bool LastSaveFailed { get; set; }

    public IReadOnlyList<LanguageInfo> Languages
        => LanguageCatalog.All;

    public GameTexts GameTexts
        => GameTexts.English;

    public GameTexts GameLanguageTexts
        => GameTexts.English;

    public AppStatus Status { get; set; } = new() { Language = LanguageCatalog.Resolve("en", gameLanguageCode: null) };

    public string DataDirectory
        => string.Empty;

    public string LogDirectory
        => string.Empty;

    public string SettingsFilePath
        => string.Empty;

    public bool IsDataFolderInLibrary { get; set; }

    public DataFolderMove? DataFolderMove
        => null;

    public bool IsDataWritable { get; set; } = true;

    public bool IsLogDirectoryWritable
        => IsLogFileAvailable;

    public bool IsLogFileAvailable { get; set; } = true;
    public int ExitCount { get; private set; }
    public List<Uri> OpenedLinks { get; } = [];
    public bool OpensLinks { get; set; } = true;
    public Exception? LinkException { get; set; }
    public bool IsWindowShown { get; set; } = true;
    public List<string> Announcements { get; } = [];

    public void Post(Action action)
    {
        if (_isOtherThread)
        {
            _posted.Enqueue(action);
        }
        else
        {
            action();
        }
    }

    /// <summary>
    /// Runs the action as the timer, the monitor or the logger does, so its work for the main thread waits for <see cref="RunPosted"/>.
    /// </summary>
    public void RunOnOtherThread(Action action)
    {
        _isOtherThread = true;

        try
        {
            action();
        }
        finally
        {
            _isOtherThread = false;
        }
    }

    /// <summary>
    /// Runs what waits for the main thread, as the message loop of the system does.
    /// </summary>
    public void RunPosted()
    {
        while (_posted.TryDequeue(out Action? action))
        {
            action();
        }
    }

    public void RaiseExiting()
        => Exiting?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Puts the window on the screen, as the tray icon does.
    /// </summary>
    public void ShowWindow()
    {
        IsWindowShown = true;
        WindowShown?.Invoke(this, EventArgs.Empty);
    }

    public void Announce(string message)
        => Announcements.Add(message);

    public bool SetLanguage(string language)
        => Change("language " + language, Current with { Language = language });

    public bool SetPreset(PresencePreset preset)
        => Change("preset " + PresetCatalog.ToSetting(preset), Current with { Preset = PresetCatalog.ToSetting(preset) });

    public bool SetTheme(ThemeMode theme)
        => Change("theme " + ThemeCatalog.ToSetting(theme), Current with { Theme = ThemeCatalog.ToSetting(theme) });

    public bool SetTemplates(PresenceTemplates templates)
        => Change("templates " + templates.Details, Current with { Templates = templates });

    public bool SetStoreButton(bool enabled)
        => Change("store button " + ((enabled) ? "on" : "off"), Current with { StoreButton = enabled });

    public string GetOwnText(OwnText text, LanguageInfo language)
        => OwnTexts.Get(text, language.Culture);

    public LanguageInfo Resolve(string setting, string? gameLanguageCode)
        => LanguageCatalog.Resolve(setting, gameLanguageCode);

    public string? ReadGameLanguageCode(string? profilePath)
        => null;

    public void LoadGameTexts(string? gameDirectory, LanguageInfo language, LanguageInfo gameLanguage)
    {
        // The window only reads the texts.
    }

    public void Start()
    {
        // The window only reads the status.
    }

    public Task StopAsync()
        => Task.CompletedTask;

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    public GamePaths ResolveGamePaths(string? runningExecutablePath)
        => new();

    public bool RefreshDataWritable()
        => IsDataWritable;

    public bool ReportLogFileFailure()
        => false;

    public Task ExitAsync()
    {
        ExitCount++;

        return Task.CompletedTask;
    }

    public bool TryBuild(in GameStateSnapshot snapshot, LanguageInfo language, out PresenceContent content)
    {
        content = new PresenceContent() { Details = string.Empty };

        return false;
    }

    public PresenceContent BuildPreview(LanguageInfo language, PresencePreset preset, PresenceTemplates templates, out bool usesExample)
    {
        usesExample = true;

        return new PresenceContent() { Details = PresetCatalog.ToSetting(preset), State = templates.Details };
    }

    public Task<bool> OpenAsync(Uri address)
    {
        OpenedLinks.Add(address);

        return (LinkException is null) ? Task.FromResult(OpensLinks) : Task.FromException<bool>(LinkException);
    }

    private bool Change(string change, AppSettings settings)
    {
        Changes.Add(change);
        Current = settings;
        SettingsChangedMessage message = new() { Settings = settings };
        _messenger.Send(message);

        return true;
    }
}
