using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;
using Microsoft.UI.Xaml;

using Tf3Drpc.App.Services.General;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// The WinUI application that hosts the MAUI app.
/// </summary>
#pragma warning disable CA1515 // The generated XamlTypeInfo.g.cs declares the class public, and the XAML of WinUI has no x:ClassModifier (CS0262, WMC0011) (2026-11-15)
#pragma warning disable CA1812 // The generated Program.g.i.cs creates it (2026-11-15)
#pragma warning disable MA0048 // MAUI takes only a file with the name App.xaml as the application of WinUI (2026-12-27)
public sealed partial class WinUIApplication : MauiWinUIApplication
#pragma warning restore CA1515, CA1812, MA0048
{
    private bool _launched;

    /// <summary>
    /// Creates the application and loads its XAML.
    /// </summary>
    public WinUIApplication()
    {
        AdministratorUtils.ExitIfRunningAsAdministrator();
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            // Before the services exist nothing can write the log, and the app ends.
            if (Services?.GetService<ExceptionReporter>() is not ExceptionReporter exceptions)
                return;

            // After a failed start the app would run without its window, and every later start would hand over to it and exit.
            if (!_launched)
            {
                exceptions.ReportEnd(e.Exception);

                return;
            }

            exceptions.Report(e.Exception);
            e.Handled = true;
        };
    }

    /// <inheritdoc/>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);
        _launched = true;
    }

    /// <inheritdoc/>
    protected override MauiApp CreateMauiApp()
        => MauiProgram.CreateMauiApp();
}
