using System;

using CommunityToolkit.Mvvm.Messaging;

using Microsoft.Extensions.DependencyInjection;

using Tf3Drpc.App.Services.Discord;
using Tf3Drpc.App.Services.Game;
using Tf3Drpc.App.Services.General;
using Tf3Drpc.App.Services.Monitor;
using Tf3Drpc.App.Services.Presence;
using Tf3Drpc.App.Services.Settings;
using Tf3Drpc.App.Services.Translation;
using Tf3Drpc.App.Views.Settings;
using Tf3Drpc.Core.Services.General;
using Tf3Drpc.Core.Services.Monitor;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Settings;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.ViewModels.Settings;

namespace Tf3Drpc.App.Extensions.General;

internal static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the services. The platform objects are created early because MAUI's lifecycle hooks need them.
        /// </summary>
        public void AddAppServices
        (
            PlatformPathService pathService,
            PlatformSingleInstanceService singleInstanceService,
            PlatformWindowService windowService,
            PlatformContrastService contrastService
        )
        {
            // These services do not depend on anything.
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
            services.AddSingleton<IPathService>(pathService);
            services.AddSingleton<ISingleInstanceService>(singleInstanceService);
            services.AddSingleton<IWindowService>(windowService);
            services.AddSingleton<IContrastService>(contrastService);
            services.AddSingleton<ExceptionReporter>();
            services.AddTransient<IMainThreadService, MainThreadService>();
            services.AddTransient<ILinkService, LinkService>();
            services.AddSingleton<IGameProcessService, GameProcessService>();
            services.AddSingleton<ITranslationService, TranslationService>();
            services.AddSingleton<IDiscordService, DiscordService>();

            // These services depend on the above services.
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IColourService, ColourService>();
            services.AddSingleton<IScreenReaderService, ScreenReaderService>();
            services.AddSingleton<IPresenceService, PresenceService>();

            // IMonitorService depends on all of the above.
            services.AddSingleton<IMonitorService, MonitorService>();

            // These services control the monitor.
            services.AddSingleton<IAppLifecycleService, AppLifecycleService>();
            services.AddSingleton<ITrayService, PlatformTrayService>();
        }

        public void AddAppViewModels()
        {
            // The view model depends on the services and lives as long as the hidden window.
            services.AddSingleton<SettingsViewModel>();

            // The page is resolved once for the window.
            services.AddTransient<SettingsPage>();

            // The window is resolved once, when MAUI creates it, and takes the page.
            services.AddTransient<SettingsWindow>();
        }
    }
}
