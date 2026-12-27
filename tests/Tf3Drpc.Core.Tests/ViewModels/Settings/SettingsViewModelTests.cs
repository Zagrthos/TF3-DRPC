using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Messages.General;
using Tf3Drpc.Core.Messages.Monitor;
using Tf3Drpc.Core.Messages.Settings;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Monitor;
using Tf3Drpc.Core.ViewModels.Settings;

using Xunit;

namespace Tf3Drpc.Core.Tests.ViewModels.Settings;

/// <summary>
/// Tests of <see cref="SettingsViewModel"/> with a fake for the services, a settable clock and a queue for the main thread that the test runs by hand.
/// </summary>
public sealed class SettingsViewModelTests : IAsyncDisposable
{
    private readonly FakeTimeProvider _clock = new();
    private readonly StrongReferenceMessenger _messenger = new();
    private readonly FakeLogger<SettingsViewModel> _mockLogger = new();
    private readonly FakeAppServices _mockServices;
    private readonly SettingsViewModel _viewModel;

    /// <summary>
    /// Creates the view model with the default settings in English.
    /// </summary>
    public SettingsViewModelTests()
    {
        _mockServices = new FakeAppServices(_messenger);
        _viewModel = CreateViewModel(_mockServices);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        _viewModel.Dispose();
        await _mockServices.DisposeAsync();
    }

    /// <summary>
    /// Creating the view model shows the saved settings and changes none of them.
    /// </summary>
    [Fact]
    public void TheSavedSettingsAreShownAndNotSavedAgain()
    {
        Assert.Equal(LanguageConstants.GameSetting, _viewModel.SelectedLanguage?.Code);
        Assert.Equal(ThemeMode.System, _viewModel.SelectedTheme?.Theme);
        Assert.Equal(PresencePreset.Career, _viewModel.SelectedPreset?.Preset);
        Assert.Equal(_mockServices.Current.Templates.Details, _viewModel.DetailsTemplate);
        Assert.Empty(_mockServices.Changes);
    }

    /// <summary>
    /// Several edits in a row are saved once, a second after the last one.
    /// </summary>
    [Fact]
    public void EditsAreSavedOnceAfterTheLastOne()
    {
        _viewModel.DetailsTemplate = "a";
        Advance(SettingsConstants.TemplateSaveDelay / 2);
        _viewModel.DetailsTemplate = "ab";
        Advance(SettingsConstants.TemplateSaveDelay / 2);
        int changesBefore = _mockServices.Changes.Count;

        Advance(SettingsConstants.TemplateSaveDelay / 2);
        Advance(SettingsConstants.TemplateSaveDelay * 3);

        Assert.Equal(0, changesBefore);
        Assert.Equal(["templates ab"], _mockServices.Changes);
    }

    /// <summary>
    /// The timer runs on a thread of its own, so the save waits for the main thread.
    /// </summary>
    [Fact]
    public void ASaveWaitsForTheMainThread()
    {
        _viewModel.StateTemplate = "a";

        _mockServices.RunOnOtherThread(() => _clock.Advance(SettingsConstants.TemplateSaveDelay));
        int changesBefore = _mockServices.Changes.Count;
        _mockServices.RunPosted();

        Assert.Equal(0, changesBefore);
        Assert.Single(_mockServices.Changes);
    }

    /// <summary>
    /// An edit that still waits is saved when the app exits, and not a second time by the timer.
    /// </summary>
    [Fact]
    public void AWaitingEditIsSavedOnExit()
    {
        _viewModel.DetailsTemplate = "a";

        _mockServices.RaiseExiting();
        Advance(SettingsConstants.TemplateSaveDelay * 2);

        Assert.Equal(["templates a"], _mockServices.Changes);
    }

    /// <summary>
    /// A new status or a change of another setting never overwrites a text that is not saved yet.
    /// </summary>
    [Fact]
    public void AWaitingEditIsNotOverwritten()
    {
        _viewModel.HoverTemplate = "typed";

        _viewModel.ShowStoreButton = true;
        SendStatus(_mockServices.Status);

        Assert.Equal("typed", _viewModel.HoverTemplate);
        Assert.Equal(["store button on"], _mockServices.Changes);
    }

    /// <summary>
    /// A change that another thread reports is shown, and only after the main thread ran.
    /// </summary>
    [Fact]
    public void AChangeFromOutsideIsShown()
    {
        PresenceTemplates templates = new() { Details = "other" };
        _mockServices.Current = new AppSettings() { Language = "de", Theme = "dark", Preset = "custom", StoreButton = true, Templates = templates };
        SettingsChangedMessage message = new() { Settings = _mockServices.Current };

        _mockServices.RunOnOtherThread(() => _messenger.Send(message));
        string? codeBefore = _viewModel.SelectedLanguage?.Code;
        _mockServices.RunPosted();

        Assert.Equal(LanguageConstants.GameSetting, codeBefore);
        Assert.Equal("de", _viewModel.SelectedLanguage?.Code);
        Assert.Equal(ThemeMode.Dark, _viewModel.SelectedTheme?.Theme);
        Assert.Equal(PresencePreset.Custom, _viewModel.SelectedPreset?.Preset);
        Assert.True(_viewModel.ShowStoreButton);
        Assert.Equal("other", _viewModel.DetailsTemplate);
        Assert.Empty(_mockServices.Changes);
    }

    /// <summary>
    /// A choice in one of the lists is saved at once.
    /// </summary>
    [Fact]
    public void AChoiceIsSavedAtOnce()
    {
        _viewModel.SelectedLanguage = _viewModel.Languages.Single(static option => string.Equals(option.Code, "fr", StringComparison.Ordinal));
        _viewModel.SelectedTheme = _viewModel.Themes.Single(static option => option.Theme is ThemeMode.Light);
        _viewModel.SelectedPreset = _viewModel.Presets.Single(static option => option.Preset is PresencePreset.Minimal);

        Assert.Equal(["language fr", "theme light", "preset minimal"], _mockServices.Changes);
    }

    /// <summary>
    /// An edit that still waits is saved before a new preset is, and the new preset stays although saving the edit shows the settings again.
    /// </summary>
    [Fact]
    public void AWaitingEditIsSavedBeforeANewPreset()
    {
        _viewModel.DetailsTemplate = "a";

        _viewModel.SelectedPreset = _viewModel.Presets.Single(static option => option.Preset is PresencePreset.Custom);

        Assert.Equal(["templates a", "preset custom"], _mockServices.Changes);
        Assert.Equal(PresencePreset.Custom, _viewModel.SelectedPreset?.Preset);
    }

    /// <summary>
    /// The preview and the description of a preset follow the text while it is typed.
    /// </summary>
    [Fact]
    public void ThePreviewFollowsTheTypedText()
    {
        _viewModel.DetailsTemplate = "typed";

        Assert.Equal("career", _viewModel.PreviewDetails);
        Assert.Equal("typed", _viewModel.PreviewState);
        Assert.True(_viewModel.IsPreviewExampleVisible);
        Assert.Equal("career\ntyped", _viewModel.SelectedPreset?.Description);
    }

    /// <summary>
    /// A new language gives every list and label its texts and keeps the choices.
    /// </summary>
    [Fact]
    public void ANewLanguageRebuildsTheListsAndKeepsTheChoices()
    {
        CultureInfo german = CultureInfo.GetCultureInfo("de-DE");
        AppStatus status = new() { Language = LanguageCatalog.Resolve("de", gameLanguageCode: null) };

        SendStatus(in status);

        Assert.Equal(LanguageCatalog.All.Count + 1, _viewModel.Languages.Count);
        Assert.Equal(OwnTexts.Get(OwnText.SameAsTheGame, german), _viewModel.SelectedLanguage?.DisplayName);
        Assert.Equal(OwnTexts.Get(OwnText.Theme, german), _viewModel.ThemeLabel);
        Assert.Equal(ThemeMode.System, _viewModel.SelectedTheme?.Theme);
        Assert.Equal(PresencePreset.Career, _viewModel.SelectedPreset?.Preset);
        Assert.Empty(_mockServices.Changes);
    }

    /// <summary>
    /// Without a presence the status says that the game is not running.
    /// </summary>
    [Fact]
    public void TheStatusSaysThatTheGameIsNotRunning()
        => Assert.Equal(OwnTexts.Get(OwnText.GameNotRunning, _mockServices.Status.Language.Culture), _viewModel.GameStatus);

    /// <summary>
    /// The status names the lines that Discord shows.
    /// </summary>
    [Theory]
    [InlineData("Playing", null, "Playing")]
    [InlineData("Playing", "1920", "Playing" + DiscordConstants.Separator + "1920")]
    public void TheStatusNamesTheShownLines(string details, string? state, string expected)
    {
        AppStatus status = _mockServices.Status with { PresenceDetails = details, PresenceState = state };

        SendStatus(in status);

        Assert.Equal(expected, _viewModel.GameStatus);
    }

    /// <summary>
    /// The warning about the settings appears when nothing can be saved, with a text of its own for a data folder in the Library of a Mac.
    /// </summary>
    [Theory]
    [InlineData(false, true, false, false, OwnText.NotWritable)]
    [InlineData(false, false, false, true, OwnText.NotWritable)]
    [InlineData(false, true, true, true, OwnText.NotWritable)]
    [InlineData(true, true, false, false, OwnText.LibraryNotWritable)]
    [InlineData(true, false, false, true, OwnText.LibraryNotWritable)]
    internal void TheWarningFollowsTheDataFolder(bool inLibrary, bool writable, bool saveFailed, bool isVisible, OwnText expected)
    {
        _mockServices.IsDataFolderInLibrary = inLibrary;
        _mockServices.IsDataWritable = writable;
        _mockServices.LastSaveFailed = saveFailed;

        SendStatus(_mockServices.Status);

        Assert.Equal(isVisible, _viewModel.IsNotWritableVisible);
        Assert.Equal(OwnTexts.Get(expected, _mockServices.Status.Language.Culture), _viewModel.NotWritableText);
    }

    /// <summary>
    /// The warning about the log appears as soon as the file fails.
    /// </summary>
    [Fact]
    public void AFailedLogFileShowsItsWarning()
    {
        bool visibleBefore = _viewModel.IsLogNotWritableVisible;
        _mockServices.IsLogFileAvailable = false;

        _mockServices.RunOnOtherThread(() => _messenger.Send(new LogFileUnavailableMessage()));
        _mockServices.RunPosted();

        Assert.False(visibleBefore);
        Assert.True(_viewModel.IsLogNotWritableVisible);
    }

    /// <summary>
    /// A warning is announced with its text when it appears, and not again by a new status.
    /// </summary>
    [Fact]
    public void AWarningIsAnnouncedOnce()
    {
        _mockServices.IsDataWritable = false;

        SendStatus(_mockServices.Status);
        SendStatus(_mockServices.Status);

        Assert.Equal([_viewModel.NotWritableText], _mockServices.Announcements);
    }

    /// <summary>
    /// A warning that went away is announced again when it comes back, also the one about the log.
    /// </summary>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void AWarningThatComesBackIsAnnouncedAgain(bool isDataWritable, bool isLogFileAvailable)
    {
        _mockServices.IsDataWritable = isDataWritable;
        _mockServices.IsLogFileAvailable = isLogFileAvailable;
        SendStatus(_mockServices.Status);
        _mockServices.IsDataWritable = true;
        _mockServices.IsLogFileAvailable = true;
        SendStatus(_mockServices.Status);

        _mockServices.IsDataWritable = isDataWritable;
        _mockServices.IsLogFileAvailable = isLogFileAvailable;
        SendStatus(_mockServices.Status);

        Assert.Equal(2, _mockServices.Announcements.Count);
        Assert.Equal(_mockServices.Announcements[0], _mockServices.Announcements[1]);
    }

    /// <summary>
    /// Both warnings that appear together are one announcement, so the second one cannot cut off the first one.
    /// </summary>
    [Fact]
    public void TwoWarningsAreOneAnnouncement()
    {
        _mockServices.IsDataWritable = false;
        _mockServices.IsLogFileAvailable = false;

        SendStatus(_mockServices.Status);

        Assert.Equal([_viewModel.NotWritableText + " " + _viewModel.LogNotWritableText], _mockServices.Announcements);
    }

    /// <summary>
    /// A warning of a hidden window waits until the window is shown, and is announced only at the first showing.
    /// </summary>
    [Fact]
    public void AWarningWaitsForTheWindow()
    {
        _mockServices.IsWindowShown = false;
        _mockServices.IsDataWritable = false;
        using SettingsViewModel viewModel = CreateViewModel(_mockServices);
        int announcedBefore = _mockServices.Announcements.Count;

        _mockServices.ShowWindow();
        _mockServices.ShowWindow();

        Assert.Equal(0, announcedBefore);
        Assert.Equal([viewModel.NotWritableText], _mockServices.Announcements);
    }

    /// <summary>
    /// A warning that went away while the window was hidden is never announced.
    /// </summary>
    [Fact]
    public void AWarningThatWentAwayIsNotAnnounced()
    {
        _mockServices.IsWindowShown = false;
        _mockServices.IsLogFileAvailable = false;
        SendStatus(_mockServices.Status);
        _mockServices.IsLogFileAvailable = true;
        SendStatus(_mockServices.Status);

        _mockServices.ShowWindow();

        Assert.Empty(_mockServices.Announcements);
    }

    /// <summary>
    /// The button Exit ends the app through the service.
    /// </summary>
    [Fact]
    public async Task ExitEndsTheAppAsync()
    {
        await _viewModel.ExitCommand.ExecuteAsync(parameter: null);

        Assert.Equal(1, _mockServices.ExitCount);
    }

    /// <summary>
    /// A link is opened without a line in the log.
    /// </summary>
    [Fact]
    public async Task ALinkIsOpenedAsync()
    {
        await _viewModel.OpenUrlCommand.ExecuteAsync("https://example.com/");

        Assert.Equal([new Uri("https://example.com/")], _mockServices.OpenedLinks);
        Assert.Empty(_mockLogger.Collector.GetSnapshot());
    }

    /// <summary>
    /// A link that no program takes is a warning in the log.
    /// </summary>
    [Fact]
    public async Task ALinkThatNoProgramTakesIsLoggedAsync()
    {
        _mockServices.OpensLinks = false;

        await _viewModel.OpenUrlCommand.ExecuteAsync("https://example.com/");

        Assert.Equal(LogLevel.Warning, _mockLogger.LatestRecord.Level);
    }

    /// <summary>
    /// A link that fails never throws out of the command and is an error in the log.
    /// </summary>
    [Fact]
    public async Task AFailedLinkIsLoggedAsync()
    {
        _mockServices.LinkException = new IOException("broken");

        await _viewModel.OpenUrlCommand.ExecuteAsync("https://example.com/");

        Assert.Equal(LogLevel.Error, _mockLogger.LatestRecord.Level);
        Assert.Same(_mockServices.LinkException, _mockLogger.LatestRecord.Exception);
    }

    private SettingsViewModel CreateViewModel(FakeAppServices services)
        => new(services, services, services, services, services, services, services, services, services, _clock, _mockLogger, _messenger);

    private void Advance(in TimeSpan time)
    {
        TimeSpan step = time;
        _mockServices.RunOnOtherThread(() => _clock.Advance(step));
        _mockServices.RunPosted();
    }

    private void SendStatus(in AppStatus status)
    {
        AppStatusChangedMessage message = new() { Status = status };
        _mockServices.RunOnOtherThread(() => _messenger.Send(message));
        _mockServices.RunPosted();
    }
}
