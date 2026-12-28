using System;
using System.Diagnostics.CodeAnalysis;

using CommunityToolkit.Mvvm.Messaging;

using CoreGraphics;

using Foundation;

using Microsoft.Extensions.Logging;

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

using static Tf3Drpc.App.Platforms.MacCatalyst.ObjCRuntimeUtils;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// The menu bar icon on macOS with its Language, Settings, Open Data Folder and Exit menu: AppKit's <c language="text">NSStatusItem</c> through the Objective-C runtime.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed class MacTrayService : ITrayService, IRecipient<AppStatusChangedMessage>, IRecipient<SettingsChangedMessage>
#pragma warning restore CA1812
{
    private const string IconName = "tray";
    private const string IconType = "png";
    private const double IconPoints = 18;
    private const double VariableLength = -1;
    private const nint StateOff = 0;
    private const nint StateOn = 1;
    private const nint SameAsGameTag = -1;
    private readonly ITranslationService _translation;
    private readonly ISettingsService _settings;
    private readonly IWindowService _windows;
    private readonly IAppLifecycleService _lifecycle;
    private readonly IMainThreadService _mainThread;
    private readonly IPathService _paths;
    private readonly ILogger<MacTrayService> _logger;
    private readonly MenuTarget _target;
    private readonly nint[] _languageItems;
    private AppStatus _status;
    private nint _statusItem;
    private nint _languageMenuItem;
    private nint _sameAsGameItem;
    private nint _settingsItem;
    private nint _openDataFolderItem;
    private nint _exitItem;

    public MacTrayService
    (
        ITranslationService translation,
        ISettingsService settings,
        IMonitorService monitor,
        IWindowService windows,
        IAppLifecycleService lifecycle,
        IMainThreadService mainThread,
        IPathService paths,
        IMessenger messenger,
        ILogger<MacTrayService> logger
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
        _paths = paths;
        _logger = logger;
        _target = new MenuTarget(this);
        _languageItems = new nint[translation.Languages.Count];
        messenger.Register<AppStatusChangedMessage>(this);
        messenger.Register<SettingsChangedMessage>(this);
        lifecycle.Exiting += OnExiting;
    }

    /// <summary>
    /// The system-wide status bar. AppKit returns the same object every time.
    /// </summary>
    private static nint SystemStatusBar
        => Send(GetClass("NSStatusBar"), "systemStatusBar");

    #region Showing and disposing

    public bool Show()
    {
        try
        {
            // The status bar returns an autoreleased item. It is kept until Dispose.
            nint statusItem = Send(SystemStatusBar, "statusItemWithLength:", VariableLength);
            _statusItem = Send(in statusItem, "retain");

            nint button = Send(in _statusItem, "button");
            nint image = CreateIcon();

            if ((button is 0) || (image is 0))
            {
                _logger.TrayCreated(created: false);
                RemoveStatusItem();

                return false;
            }

            Send(in button, "setImage:", in image);
            Send(in image, "release");
            using NSString toolTip = new(AppConstants.ApplicationName);
            Send(in button, "setToolTip:", toolTip.Handle);
            Send(in _statusItem, "setMenu:", BuildMenu());
            RefreshTexts(in _status);
            _logger.TrayCreated(created: true);

            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or ObjCRuntime.ObjCException)
        {
            _logger.TrayFailed(exception);
            RemoveStatusItem();

            return false;
        }
    }

    public void Receive(AppStatusChangedMessage message)
        => _mainThread.Post(() => RefreshTexts(message.Status));

    public void Receive(SettingsChangedMessage message)
        => _mainThread.Post(() => RefreshTexts(in _status));

    public void Dispose()
    {
        RemoveStatusItem();
        _target.Dispose();
    }

    private void RemoveStatusItem()
    {
        if (_statusItem is 0)
            return;

        Send(SystemStatusBar, "removeStatusItem:", in _statusItem);
        Send(in _statusItem, "release");
        _statusItem = 0;
    }

    #endregion Showing and disposing

    #region Menu

    /// <summary>
    /// The bundle's icon at 18 points, the menu bar's icon size, with 36 pixels for Retina displays.
    /// </summary>
    private static nint CreateIcon()
    {
        string? path = NSBundle.MainBundle.PathForResource(IconName, IconType);

        if (path is null)
            return 0;

        using NSString nativePath = new(path);
        nint allocated = Send(GetClass("NSImage"), "alloc");
        nint image = Send(in allocated, "initWithContentsOfFile:", nativePath.Handle);

        if (image is not 0)
        {
            CGSize size = new(IconPoints, IconPoints);
            SendSize(in image, "setSize:", size);
        }

        return image;
    }

    private static nint CreateMenu()
    {
        using NSString title = new(string.Empty);

        nint allocated = Send(GetClass("NSMenu"), "alloc");

        return Send(in allocated, "initWithTitle:", title.Handle);
    }

    /// <summary>
    /// Adds the item to the menu, which then owns it.
    /// </summary>
    private static void Add(in nint menu, in nint item)
    {
        Send(in menu, "addItem:", in item);
        Send(in item, "release");
    }

    private static void SetTitle(in nint item, string text)
    {
        using NSString title = new(text);
        Send(in item, "setTitle:", title.Handle);
    }

    private static void SetChecked(in nint item, bool isChecked)
        => SendInteger(in item, "setState:", (isChecked) ? StateOn : StateOff);

    /// <summary>
    /// An item without an action is for a submenu, which AppKit keeps enabled on its own.
    /// </summary>
    private nint CreateItem(string? action, in nint tag)
    {
        using NSString title = new(string.Empty);
        using NSString keyEquivalent = new(string.Empty);
        nint selector = (action is null) ? 0 : ObjCRuntime.Selector.GetHandle(action);
        nint allocated = Send(GetClass("NSMenuItem"), "alloc");
        nint item = Send(in allocated, "initWithTitle:action:keyEquivalent:", title.Handle, in selector, keyEquivalent.Handle);

        if (action is not null)
            Send(in item, "setTarget:", _target.Handle);

        SendInteger(in item, "setTag:", in tag);

        return item;
    }

    private nint BuildMenu()
    {
        nint languageMenu = CreateMenu();
        _sameAsGameItem = CreateItem(MenuTarget.LanguageAction, SameAsGameTag);
        Add(in languageMenu, in _sameAsGameItem);

        for (int i = 0; i < _languageItems.Length; i++)
        {
            _languageItems[i] = CreateItem(MenuTarget.LanguageAction, i);
            Add(in languageMenu, in _languageItems[i]);
        }

        nint menu = CreateMenu();
        _languageMenuItem = CreateItem(action: null, 0);
        Send(in _languageMenuItem, "setSubmenu:", in languageMenu);
        Send(in languageMenu, "release");
        Add(in menu, in _languageMenuItem);
        _settingsItem = CreateItem(MenuTarget.SettingsAction, 0);
        Add(in menu, in _settingsItem);
        _openDataFolderItem = CreateItem(MenuTarget.OpenDataFolderAction, 0);
        Add(in menu, in _openDataFolderItem);
        nint separator = Send(GetClass("NSMenuItem"), "separatorItem");
        Send(in menu, "addItem:", in separator);
        _exitItem = CreateItem(MenuTarget.ExitAction, 0);
        Add(in menu, in _exitItem);

        // The status item keeps the menu.
        Send(in menu, "autorelease");

        return menu;
    }

    private void RefreshTexts(in AppStatus status)
    {
        _status = status;

        if (_statusItem is 0)
            return;

        LanguageInfo language = status.Language;
        string setting = _settings.Current.Language;
        SetTitle(in _languageMenuItem, _translation.GetOwnText(OwnText.Language, language));
        SetTitle(in _settingsItem, _translation.GetOwnText(OwnText.Settings, language));
        SetTitle(in _openDataFolderItem, _translation.GetOwnText(OwnText.MacMenuOpenDataFolder, language));
        SetTitle(in _exitItem, _translation.GetOwnText(OwnText.Exit, language));
        SetTitle(in _sameAsGameItem, _translation.GetOwnText(OwnText.SameAsTheGame, language));
        SetChecked(in _sameAsGameItem, string.Equals(setting, LanguageConstants.GameSetting, StringComparison.Ordinal));

        for (int i = 0; i < _languageItems.Length; i++)
        {
            SetTitle(in _languageItems[i], _translation.Languages[i].NativeName);
            SetChecked(in _languageItems[i], string.Equals(setting, _translation.Languages[i].Code, StringComparison.Ordinal));
        }
    }

    #endregion Menu

    #region Menu events

    internal void OnLanguageClicked(in nint tag)
    {
        string code = (tag == SameAsGameTag)
            ? LanguageConstants.GameSetting
            : _translation.Languages[int.CreateChecked(tag)].Code;

        _ = _settings.SetLanguage(code);
        RefreshTexts(in _status);
    }

    internal void OnSettingsClicked()
        => _windows.ShowSettings();

    internal void OnOpenDataFolderClicked()
    {
        using NSString path = new(_paths.DataDirectory);
        nint url = Send(GetClass("NSURL"), "fileURLWithPath:", path.Handle);
        nint workspace = Send(GetClass("NSWorkspace"), "sharedWorkspace");
        Send(in workspace, "openURL:", in url);
    }

    [SuppressMessage("Naming", "RCS1046:Asynchronous method name should end with 'Async'", Justification = "The suffix promises a task, and this handler has none (2026-12-27).")]
    [SuppressMessage("Usage", "MA0155:Do not use async void methods", Justification = "The event of the menu item takes no task (2026-12-27).")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "An exception that leaves the handler would end the process without a line in the log (2026-12-27).")]
    internal async void OnExitClicked()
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

    private void OnExiting(object? sender, EventArgs e)
        => Dispose();

    #endregion Menu events
}
