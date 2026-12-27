using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

using Tf3Drpc.App.Constants;
using Tf3Drpc.App.Logging.General;
using Tf3Drpc.App.Services.General;
using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Messages.Monitor;
using Tf3Drpc.Core.Messages.Settings;
using Tf3Drpc.Core.Models.Translation;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Monitor;

using WinUIEx;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// The tray icon on Windows with its Language, Settings and Exit menu.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed class WindowsTrayService : ITrayService, IRecipient<AppStatusChangedMessage>, IRecipient<SettingsChangedMessage>
#pragma warning restore CA1812
{
    private const uint TrayIconId = 1;
    private readonly ITranslationService _translation;
    private readonly ISettingsService _settings;
    private readonly IWindowService _windows;
    private readonly IAppLifecycleService _lifecycle;
    private readonly IMainThreadService _mainThread;
    private readonly ILogger<WindowsTrayService> _logger;
    private readonly MenuFlyoutSubItem _languageMenu = new();
    private readonly MenuFlyoutItem _settingsItem = new();
    private readonly MenuFlyoutItem _exitItem = new();
    private readonly ToggleMenuFlyoutItem _sameAsGameItem = new() { Tag = LanguageConstants.GameSetting };
    private readonly ToggleMenuFlyoutItem[] _languageItems;
    private AppStatus _status;
    private TrayIcon? _icon;
    private MenuFlyout? _flyout;

    public WindowsTrayService
    (
        ITranslationService translation,
        ISettingsService settings,
        IMonitorService monitor,
        IWindowService windows,
        IAppLifecycleService lifecycle,
        IMainThreadService mainThread,
        IMessenger messenger,
        ILogger<WindowsTrayService> logger
    )
    {
        ArgumentNullException.ThrowIfNull(translation);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _translation = translation;
        _settings = settings;
        _status = monitor.Status;
        _windows = windows;
        _lifecycle = lifecycle;
        _mainThread = mainThread;
        _logger = logger;
        _languageItems = new ToggleMenuFlyoutItem[translation.Languages.Count];
        messenger.Register<AppStatusChangedMessage>(this);
        messenger.Register<SettingsChangedMessage>(this);
        lifecycle.Exiting += OnExiting;
    }

    #region Showing and disposing

    public bool Show()
    {
        try
        {
            BuildMenu();

            string iconPath = Path.Join(AppContext.BaseDirectory, AppConstants.TrayIconFileName);
            _flyout = new MenuFlyout();
            _flyout.Items.Add(_languageMenu);
            _flyout.Items.Add(_settingsItem);
            _flyout.Items.Add(new MenuFlyoutSeparator());
            _flyout.Items.Add(_exitItem);

            _icon = new TrayIcon(TrayIconId, iconPath, AppConstants.ApplicationName)
            {
                IsVisible = true
            };
            _icon.LeftDoubleClick += OnTrayDoubleClick;
            _icon.ContextMenu += OnTrayContextMenu;
            RefreshTexts(in _status);
            _logger.TrayCreated(_icon.IsVisible);

            return _icon.IsVisible;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or IOException or System.Runtime.InteropServices.COMException)
        {
            _logger.TrayFailed(exception);

            return false;
        }
    }

    public void Receive(AppStatusChangedMessage message)
        => _mainThread.Post(() => RefreshTexts(message.Status));

    public void Receive(SettingsChangedMessage message)
        => _mainThread.Post(() => RefreshTexts(in _status));

    public void Dispose()
    {
        _icon?.Dispose();
        _icon = null;
    }

    #endregion Showing and disposing

    #region Tray events

    private void OnTrayDoubleClick(TrayIcon sender, TrayIconEventArgs e)
        => _windows.ShowSettings();

    private void OnTrayContextMenu(TrayIcon sender, TrayIconEventArgs e)
        => e.Flyout = _flyout;

    private void OnExiting(object? sender, EventArgs e)
        => Dispose();

    #endregion Tray events

    #region Menu

    private void BuildMenu()
    {
        _sameAsGameItem.Click += OnLanguageClicked;
        _languageMenu.Items.Add(_sameAsGameItem);

        for (int i = 0; i < _languageItems.Length; i++)
        {
            LanguageInfo language = _translation.Languages[i];
            ToggleMenuFlyoutItem item = new() { Text = language.NativeName, Tag = language.Code };
            item.Click += OnLanguageClicked;
            _languageItems[i] = item;
            _languageMenu.Items.Add(item);
        }

        _settingsItem.Click += OnSettingsClicked;
        _exitItem.Click += OnExitClicked;
    }

    private void RefreshTexts(in AppStatus status)
    {
        _status = status;
        LanguageInfo language = status.Language;
        string setting = _settings.Current.Language;
        _languageMenu.Text = _translation.GetOwnText(OwnText.Language, language);
        _settingsItem.Text = _translation.GetOwnText(OwnText.Settings, language);
        _exitItem.Text = _translation.GetOwnText(OwnText.Exit, language);
        _sameAsGameItem.Text = _translation.GetOwnText(OwnText.SameAsTheGame, language);
        _sameAsGameItem.IsChecked = string.Equals(setting, LanguageConstants.GameSetting, StringComparison.Ordinal);

        for (int i = 0; i < _languageItems.Length; i++)
        {
            _languageItems[i].IsChecked = string.Equals(setting, _translation.Languages[i].Code, StringComparison.Ordinal);
        }
    }

    #endregion Menu

    #region Menu events

    private void OnLanguageClicked(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string code })
            _ = _settings.SetLanguage(code);

        RefreshTexts(in _status);
    }

    private void OnSettingsClicked(object sender, RoutedEventArgs e)
        => _windows.ShowSettings();

    [SuppressMessage("Naming", "RCS1046:Asynchronous method name should end with 'Async'", Justification = "The suffix promises a task, and this handler has none (2026-12-27).")]
    [SuppressMessage("Usage", "MA0155:Do not use async void methods", Justification = "The event of the menu item takes no task (2026-12-27).")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "An exception that leaves the handler would end the process without a line in the log (2026-12-27).")]
    private async void OnExitClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            await _lifecycle.ExitAsync();
        }
        catch (Exception exception)
        {
            _logger.ExitFailed(exception);
        }
    }

    #endregion Menu events
}
