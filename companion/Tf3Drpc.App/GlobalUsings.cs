// The platform implementations of the services and helpers, named once for all platforms. MauiProgram creates
// and ServiceCollectionExtensions registers the services through these names.
#pragma warning disable RCS1056 // One name for the type of each platform keeps the conditions out of every file that uses it (2026-12-27)
#if WINDOWS
global using PlatformContrastService = Tf3Drpc.App.Platforms.Windows.WindowsContrastService;
global using PlatformPathService = Tf3Drpc.App.Platforms.Windows.WindowsPathService;
global using PlatformProcessOwnerUtils = Tf3Drpc.App.Platforms.Windows.ProcessOwnerUtils;
global using PlatformSingleInstanceService = Tf3Drpc.App.Platforms.Windows.WindowsSingleInstanceService;
global using PlatformTrayService = Tf3Drpc.App.Platforms.Windows.WindowsTrayService;
global using PlatformWindowService = Tf3Drpc.App.Platforms.Windows.WindowsWindowService;
#elif MACCATALYST
global using PlatformContrastService = Tf3Drpc.App.Platforms.MacCatalyst.MacContrastService;
global using PlatformPathService = Tf3Drpc.App.Platforms.MacCatalyst.MacPathService;
global using PlatformProcessOwnerUtils = Tf3Drpc.App.Platforms.MacCatalyst.ProcessOwnerUtils;
global using PlatformSingleInstanceService = Tf3Drpc.App.Platforms.MacCatalyst.MacSingleInstanceService;
global using PlatformTrayService = Tf3Drpc.App.Platforms.MacCatalyst.MacTrayService;
global using PlatformWindowService = Tf3Drpc.App.Platforms.MacCatalyst.MacWindowService;
#else
#error Name the platform services of the new platform here.
#endif
#pragma warning restore RCS1056
