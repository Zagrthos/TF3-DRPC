using System;
using System.Diagnostics.CodeAnalysis;

using Microsoft.Maui.ApplicationModel;
using Microsoft.Windows.AppLifecycle;

using Tf3Drpc.App.Services.General;

namespace Tf3Drpc.App.Platforms.Windows;

/// <summary>
/// Single instance through the Windows App SDK: a second start redirects to the first and exits.
/// </summary>
internal sealed class WindowsSingleInstanceService : ISingleInstanceService
{
    private const string InstanceKey = "TF3-DRPC";
    private bool _initialActivationSeen;

    public event EventHandler? ActivationRequested;

    /// <summary>
    /// The handler for MAUI's <c language="csharp">OnAppInstanceActivated</c> lifecycle hook. <see langword="true"/> means the activation is handled.
    /// </summary>
    public bool HandleActivation(Microsoft.UI.Xaml.Application application, AppActivationArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(application);
        AppInstance keyInstance = AppInstance.FindOrRegisterForKey(InstanceKey);

        if (!keyInstance.IsCurrent)
        {
            RedirectAndExit(application, keyInstance, arguments);

            return true;
        }

        if (_initialActivationSeen)
            MainThread.BeginInvokeOnMainThread(RaiseActivationRequested);

        _initialActivationSeen = true;

        return false;
    }

    [SuppressMessage("Naming", "RCS1046:Asynchronous method name should end with 'Async'", Justification = "The suffix promises a task, and this method has none (2026-12-27).")]
    [SuppressMessage("Major Code Smell", "S3168:\"async\" methods should not return \"void\"", Justification = "The hook has to answer at once, and this process ends right after the redirection (2026-12-27).")]
    [SuppressMessage("Usage", "MA0155:Do not use async void methods", Justification = "The hook has to answer at once, and this process ends right after the redirection (2026-12-27).")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This process has no log and no window yet, and it ends in any case (2026-12-27).")]
    [SuppressMessage("Roslynator", "RCS1075:Avoid empty catch clause that catches System.Exception", Justification = "This process has no log and no window yet, and it ends in any case (2026-12-27).")]
    private static async void RedirectAndExit(Microsoft.UI.Xaml.Application application, AppInstance keyInstance, AppActivationArguments arguments)
    {
        try
        {
            await keyInstance.RedirectActivationToAsync(arguments);
        }
        catch (Exception)
        {
            // The running app stays as it is, and the user can start it again.
        }
        finally
        {
            application.Exit();
        }
    }

    private void RaiseActivationRequested()
        => ActivationRequested?.Invoke(this, EventArgs.Empty);
}
