using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Logging.General;
using Tf3Drpc.Core.Messages.General;
using Tf3Drpc.Core.Messages.Monitor;
using Tf3Drpc.Core.Messages.Settings;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Monitor;
using Tf3Drpc.Core.Structs.Presence;
using Tf3Drpc.Core.Utilities.General;

namespace Tf3Drpc.Core.ViewModels.Settings;

/// <summary>
/// The state of the settings window: language, theme and preset choice, the custom templates, the store button, a preview and a read-only status.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed partial class SettingsViewModel : ObservableRecipient, IDisposable, IRecipient<AppStatusChangedMessage>, IRecipient<SettingsChangedMessage>, IRecipient<LogFileUnavailableMessage>
#pragma warning restore CA1812
{
    private readonly ISettingsService _settings;
    private readonly ITranslationService _translation;
    private readonly IPathService _paths;
    private readonly IAppLifecycleService _lifecycle;
    private readonly IPresenceService _presence;
    private readonly IMainThreadService _mainThread;
    private readonly ILinkService _links;
    private readonly IScreenReaderService _screenReader;
    private readonly ILogger<SettingsViewModel> _logger;
    private readonly ITimer _saveTimer;
    private readonly ObservableCollection<LanguageOption> _languages = [];
    private readonly ObservableCollection<ThemeOption> _themes = [];
    private readonly ObservableCollection<PresetOption> _presets = [];
    private readonly ObservableCollection<PlaceholderOption> _placeholders = [];
    private AppStatus _status;
    private string? _builtForLanguage;
    private bool _updating;
    private bool _hasPendingEdit;
    private bool _isNotWritableAnnounced;
    private bool _isLogNotWritableAnnounced;

    public SettingsViewModel
    (
        ISettingsService settings,
        ITranslationService translation,
        IMonitorService monitor,
        IPathService paths,
        IAppLifecycleService lifecycle,
        IPresenceService presence,
        IMainThreadService mainThread,
        ILinkService links,
        IScreenReaderService screenReader,
        TimeProvider timeProvider,
        ILogger<SettingsViewModel> logger,
        IMessenger messenger
    )
        : base(messenger)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(screenReader);
        _settings = settings;
        _translation = translation;
        _paths = paths;
        _lifecycle = lifecycle;
        _presence = presence;
        _mainThread = mainThread;
        _links = links;
        _screenReader = screenReader;
        _logger = logger;
        _saveTimer = timeProvider.CreateTimer(OnSaveTimerTick, state: null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        RecipientUtils.Activate(this);

        // Both Exit routes end here, so a template edit still waiting for its save timer is kept.
        lifecycle.Exiting += OnExiting;
        screenReader.WindowShown += (_, _) => AnnounceWarnings();
        Refresh(monitor.Status);
    }

    /// <summary>
    /// Registers each message by its type. The base method would look for them by reflection.
    /// </summary>
    [RequiresUnreferencedCode("The base method needs it.")]
    [RequiresDynamicCode("The base method needs it.")]
    protected override void OnActivated()
    {
        Messenger.Register<AppStatusChangedMessage>(this);
        Messenger.Register<SettingsChangedMessage>(this);
        Messenger.Register<LogFileUnavailableMessage>(this);
    }

    #region Properties

    public ReadOnlyObservableCollection<LanguageOption> Languages
        => field ??= new ReadOnlyObservableCollection<LanguageOption>(_languages);

    [ObservableProperty]
    public partial LanguageOption? SelectedLanguage { get; set; }

    public ReadOnlyObservableCollection<ThemeOption> Themes
        => field ??= new ReadOnlyObservableCollection<ThemeOption>(_themes);

    [ObservableProperty]
    public partial ThemeOption? SelectedTheme { get; set; }

    public ReadOnlyObservableCollection<PresetOption> Presets
        => field ??= new ReadOnlyObservableCollection<PresetOption>(_presets);

    [ObservableProperty]
    public partial PresetOption? SelectedPreset { get; set; }

    [ObservableProperty]
    public partial string DetailsTemplate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StateTemplate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string HoverTemplate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TemplateFirstLineLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TemplateSecondLineLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string TemplateHoverLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PlaceholdersLabel { get; set; } = string.Empty;

    public ReadOnlyObservableCollection<PlaceholderOption> Placeholders
        => field ??= new ReadOnlyObservableCollection<PlaceholderOption>(_placeholders);

    [ObservableProperty]
    public partial string PrivateHint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewDetails { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewState { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewHover { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PreviewExampleText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsPreviewExampleVisible { get; set; }

    [ObservableProperty]
    public partial string PreviewButton { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool ShowStoreButton { get; set; }

    [ObservableProperty]
    public partial string ShowStoreButtonLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StoreButtonHint { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NotWritableText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsNotWritableVisible { get; set; }

    [ObservableProperty]
    public partial string LogNotWritableText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsLogNotWritableVisible { get; set; }

    [ObservableProperty]
    public partial string LanguageLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ThemeLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PresetLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ExitText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string GameStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int? GameBuild { get; set; }

    [ObservableProperty]
    public partial string DiscordStatus { get; set; } = string.Empty;

    #endregion Properties

    public void Dispose()
        => _saveTimer.Dispose();

    #region Message handling

    public void Receive(AppStatusChangedMessage message)
        => _mainThread.Post(() => Refresh(message.Status));

    public void Receive(SettingsChangedMessage message)
        => _mainThread.Post(() => Refresh(in _status));

    public void Receive(LogFileUnavailableMessage message)
        => _mainThread.Post(() => Refresh(in _status));

    #endregion Message handling

    #region Commands

    [RelayCommand]
    private async Task ExitAsync()
        => await _lifecycle.ExitAsync();

    /// <summary>
    /// Concurrent runs stay allowed: a disabled button would make WinUI move the keyboard focus away, to Exit.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "A failing link must never throw out of the command (2026-10-24).")]
    private async Task OpenUrlAsync(string url)
    {
        try
        {
            Uri uri = new(url);

            if (!await _links.OpenAsync(uri))
                _logger.UrlNotOpened(url);
        }
        catch (Exception exception)
        {
            _logger.UrlOpenFailed(url, exception);
        }
    }

    #endregion Commands

    #region Language selection

    partial void OnSelectedLanguageChanged(LanguageOption? value)
    {
        if (!_updating && (value is not null))
            _ = _settings.SetLanguage(value.Code);
    }

    #endregion Language selection

    #region Theme selection

    partial void OnSelectedThemeChanged(ThemeOption? value)
    {
        if (!_updating && (value is not null))
            _ = _settings.SetTheme(value.Theme);
    }

    #endregion Theme selection

    #region Preset selection

    partial void OnSelectedPresetChanged(PresetOption? value)
    {
        if (_updating || (value is null))
            return;

        FlushPendingEdit();
        _ = _settings.SetPreset(value.Preset);
        RefreshPreview();
    }

    #endregion Preset selection

    #region Store button

    partial void OnShowStoreButtonChanged(bool value)
    {
        if (_updating)
            return;

        _ = _settings.SetStoreButton(value);
        RefreshPreview();
    }

    #endregion Store button

    #region Template editing

    partial void OnDetailsTemplateChanged(string value)
        => OnTemplateEdited();

    partial void OnStateTemplateChanged(string value)
        => OnTemplateEdited();

    partial void OnHoverTemplateChanged(string value)
        => OnTemplateEdited();

    private void OnTemplateEdited()
    {
        if (_updating)
            return;

        _hasPendingEdit = true;
        RefreshPreview();

        // Each edit starts the delay again, so the file is written once the user stops typing.
        _saveTimer.Change(SettingsConstants.TemplateSaveDelay, Timeout.InfiniteTimeSpan);
    }

    private void OnSaveTimerTick(object? state)
        => _mainThread.Post(FlushPendingEdit);

    private void OnExiting(object? sender, EventArgs e)
        => FlushPendingEdit();

    private void FlushPendingEdit()
    {
        if (!_hasPendingEdit)
            return;

        _hasPendingEdit = false;
        _saveTimer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _ = _settings.SetTemplates(GetEditedTemplates());
    }

    private PresenceTemplates GetEditedTemplates()
        => new() { Details = DetailsTemplate, State = StateTemplate, Hover = HoverTemplate };

    #endregion Template editing

    #region Preview

    private void RefreshPreview()
    {
        PresencePreset preset = SelectedPreset?.Preset ?? PresencePreset.Career;
        PresenceContent content = _presence.BuildPreview(_status.Language, preset, GetEditedTemplates(), out bool usesExample);

        PreviewDetails = content.Details;
        PreviewState = content.State ?? string.Empty;
        PreviewHover = content.LargeImageText ?? DiscordConstants.LargeImageText;
        PreviewButton = content.ButtonLabel ?? string.Empty;
        IsPreviewExampleVisible = usesExample;
    }

    private string DescribePreset(PresencePreset preset)
    {
        PresenceTemplates templates = GetEditedTemplates();

        return PresenceDescription.Describe(preset, shown => _presence.BuildPreview(_status.Language, shown, templates, out _));
    }

    #endregion Preview

    #region Status refresh

    private void Refresh(in AppStatus status)
    {
        _status = status;
        LanguageInfo language = status.Language;
        _updating = true;

        try
        {
            if (!string.Equals(_builtForLanguage, language.Code, StringComparison.Ordinal))
            {
                BuildLanguages(language);
                BuildThemes(language);
                BuildPresets(language);
                BuildPlaceholders(language);
                _builtForLanguage = language.Code;
            }

            SelectedLanguage = FindOption(_settings.Current.Language);
            SelectedTheme = FindThemeOption(_settings.Current.Theme);
            SelectedPreset = FindPresetOption(_settings.Current.Preset);
            ShowStoreButton = _settings.Current.StoreButton;

            // Never overwrite what the user typed and has not saved yet.
            if (!_hasPendingEdit)
            {
                PresenceTemplates templates = _settings.Current.Templates;
                DetailsTemplate = templates.Details;
                StateTemplate = templates.State;
                HoverTemplate = templates.Hover;
            }
        }
        finally
        {
            _updating = false;
        }

        IsNotWritableVisible = !_paths.IsDataWritable || _settings.LastSaveFailed;
        OwnText notWritable = (_paths.IsDataFolderInLibrary) ? OwnText.LibraryNotWritable : OwnText.NotWritable;
        NotWritableText = _translation.GetOwnText(notWritable, language);
        IsLogNotWritableVisible = !_paths.IsLogFileAvailable;
        LogNotWritableText = _translation.GetOwnText(OwnText.LogNotWritable, language);
        LanguageLabel = _translation.GetOwnText(OwnText.Language, language);
        ThemeLabel = _translation.GetOwnText(OwnText.Theme, language);
        PresetLabel = _translation.GetOwnText(OwnText.StatusAppearance, language);
        TemplateFirstLineLabel = _translation.GetOwnText(OwnText.TemplateFirstLine, language);
        TemplateSecondLineLabel = _translation.GetOwnText(OwnText.TemplateSecondLine, language);
        TemplateHoverLabel = _translation.GetOwnText(OwnText.TemplateHoverText, language);
        PlaceholdersLabel = _translation.GetOwnText(OwnText.Placeholders, language);
        PrivateHint = _translation.GetOwnText(OwnText.PrivateHint, language);
        ShowStoreButtonLabel = _translation.GetOwnText(OwnText.ShowStoreButton, language);
        StoreButtonHint = _translation.GetOwnText(OwnText.StoreButtonHint, language);
        PreviewLabel = _translation.GetOwnText(OwnText.Preview, language);
        PreviewExampleText = _translation.GetOwnText(OwnText.PreviewExample, language);
        ExitText = _translation.GetOwnText(OwnText.Exit, language);
        GameStatus = BuildGameStatus(in status, language);
        GameBuild = status.Game.GameBuild;
        OwnText discord = (status.DiscordConnected) ? OwnText.DiscordConnected : OwnText.DiscordNotConnected;
        DiscordStatus = _translation.GetOwnText(discord, language);
        RefreshPreview();
        AnnounceWarnings();
    }

    /// <summary>
    /// Announces each warning once each time it appears, and only while the window is there to be read.
    /// </summary>
    private void AnnounceWarnings()
    {
        _isNotWritableAnnounced &= IsNotWritableVisible;
        _isLogNotWritableAnnounced &= IsLogNotWritableVisible;

        if (!_screenReader.IsWindowShown)
            return;

        List<string> warnings = [];

        if (IsNotWritableVisible && !_isNotWritableAnnounced)
        {
            _isNotWritableAnnounced = true;
            warnings.Add(NotWritableText);
        }

        if (IsLogNotWritableVisible && !_isLogNotWritableAnnounced)
        {
            _isLogNotWritableAnnounced = true;
            warnings.Add(LogNotWritableText);
        }

        // One message for both, because a screen reader drops an announcement for the one that follows at once.
        if (warnings.Count is > 0)
            _screenReader.Announce(string.Join(' ', warnings));
    }

    private string BuildGameStatus(in AppStatus status, LanguageInfo language)
    {
        if (status.PresenceDetails is null)
            return _translation.GetOwnText(OwnText.GameNotRunning, language);

        return (status.PresenceState is null)
            ? status.PresenceDetails
            : (status.PresenceDetails + DiscordConstants.Separator + status.PresenceState);
    }

    private void BuildLanguages(LanguageInfo language)
    {
        _languages.Clear();
        LanguageOption gameOption = new() { Code = LanguageConstants.GameSetting, DisplayName = _translation.GetOwnText(OwnText.SameAsTheGame, language) };
        _languages.Add(gameOption);

        for (int i = 0; i < _translation.Languages.Count; i++)
        {
            LanguageInfo entry = _translation.Languages[i];
            LanguageOption option = new() { Code = entry.Code, DisplayName = entry.NativeName };
            _languages.Add(option);
        }
    }

    private void BuildThemes(LanguageInfo language)
    {
        _themes.Clear();

        for (int i = 0; i < ThemeCatalog.All.Count; i++)
        {
            ThemeMode theme = ThemeCatalog.All[i];
            ThemeOption option = new() { Theme = theme, DisplayName = _translation.GetOwnText(ThemeCatalog.GetDisplayText(theme), language) };
            _themes.Add(option);
        }
    }

    private void BuildPresets(LanguageInfo language)
    {
        _presets.Clear();

        for (int i = 0; i < PresetCatalog.All.Count; i++)
        {
            PresencePreset preset = PresetCatalog.All[i];
            PresetOption option = new() { Preset = preset, DisplayName = _translation.GetOwnText(PresetCatalog.GetDisplayText(preset), language), Describe = () => DescribePreset(preset) };
            _presets.Add(option);
        }
    }

    private void BuildPlaceholders(LanguageInfo language)
    {
        _placeholders.Clear();

        for (int i = 0; i < PlaceholderCatalog.All.Count; i++)
        {
            PlaceholderInfo placeholder = PlaceholderCatalog.All[i];
            string description = _translation.GetOwnText(placeholder.Description, language);
            PlaceholderOption option = new() { Name = placeholder.Name, Description = description, IsPrivate = placeholder.IsPrivate };
            _placeholders.Add(option);
        }
    }

    private ThemeOption? FindThemeOption(string setting)
    {
        ThemeMode wanted = (ThemeCatalog.TryParse(setting, out ThemeMode parsed)) ? parsed : ThemeMode.System;

        for (int i = 0; i < Themes.Count; i++)
        {
            if (Themes[i].Theme == wanted)
                return Themes[i];
        }

        return null;
    }

    private PresetOption? FindPresetOption(string setting)
    {
        PresencePreset wanted = (PresetCatalog.TryParse(setting, out PresencePreset parsed))
            ? parsed
            : PresencePreset.Career;

        for (int i = 0; i < Presets.Count; i++)
        {
            if (Presets[i].Preset == wanted)
                return Presets[i];
        }

        return null;
    }

    private LanguageOption? FindOption(string code)
    {
        for (int i = 0; i < Languages.Count; i++)
        {
            if (string.Equals(Languages[i].Code, code, StringComparison.Ordinal))
                return Languages[i];
        }

        return null;
    }

    #endregion Status refresh
}
