using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Messages.Settings;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Settings;

namespace Tf3Drpc.App.Services.Settings;

/// <summary>
/// Sets the theme of the MAUI application.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-27)
internal sealed class ThemeService(ISettingsService settings, IMainThreadService mainThread, IMessenger messenger) : IThemeService, IRecipient<SettingsChangedMessage>
#pragma warning restore CA1812
{
    private readonly ISettingsService _settings = settings;
    private readonly IMainThreadService _mainThread = mainThread;
    private readonly IMessenger _messenger = messenger;

    public void Attach()
    {
        _messenger.Register(this);
        Apply(_settings.Current.Theme);
    }

    public void Receive(SettingsChangedMessage message)
        => _mainThread.Post(() => Apply(message.Settings.Theme));

    private static void Apply(string setting)
    {
        if (Application.Current is not Application application)
            return;

        ThemeMode mode = (ThemeCatalog.TryParse(setting, out ThemeMode parsed)) ? parsed : ThemeMode.System;

        AppTheme theme = mode switch
        {
            ThemeMode.Light => AppTheme.Light,
            ThemeMode.Dark => AppTheme.Dark,
            ThemeMode.System => AppTheme.Unspecified,
            _ => AppTheme.Unspecified
        };

        if (application.UserAppTheme != theme)
            application.UserAppTheme = theme;
    }
}
