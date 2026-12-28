using System;
using System.Diagnostics.CodeAnalysis;

using Foundation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Hosting;

using ObjCRuntime;

using Tf3Drpc.App.Services.General;
using Tf3Drpc.Core.Services.General;

using UIKit;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Starts the MAUI app on Mac Catalyst.
/// </summary>
[Register("AppDelegate")]
#pragma warning disable CA1812 // UIKit creates it (2026-10-24)
internal sealed class AppDelegate : MauiUIApplicationDelegate
#pragma warning restore CA1812
{
    private const string SystemQuitAction = "terminate:";
    private const string QuitAction = "quitThroughLifecycle";
    private const string QuitKey = "q";
    private IServiceProvider? _services;

    public override void BuildMenu(IUIMenuBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.BuildMenu(builder);

        // The system's Quit (Cmd+Q) ends the process at once. This one leaves through the app's exit steps, like Exit.
        string? quitMenu = UIMenuIdentifier.Quit.GetConstant();

        if (quitMenu is not null)
            builder.ReplaceChildrenOfMenu(quitMenu, ReplaceQuit);
    }

    /// <summary>
    /// Answers the replaced Quit command, which UIKit sends up the responder chain to the app delegate.
    /// </summary>
    [Export(QuitAction)]
    [SuppressMessage("Naming", "RCS1046:Asynchronous method name should end with 'Async'", Justification = "The suffix promises a task, and this handler has none (2026-12-27).")]
    [SuppressMessage("Major Code Smell", "S3168:\"async\" methods should not return \"void\"", Justification = "An Objective-C action returns nothing (2026-12-27).")]
    [SuppressMessage("Usage", "MA0155:Do not use async void methods", Justification = "An Objective-C action returns nothing (2026-12-27).")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "An exception that leaves the handler would end the process without a line in the log (2026-12-27).")]
    public async void QuitThroughLifecycle()
    {
        _services ??= IPlatformApplication.Current?.Services;
        IServiceProvider? services = _services;

        if (services is null)
            return;

        if (services.GetService<IAppLifecycleService>() is not IAppLifecycleService lifecycle)
            return;

        try
        {
            await lifecycle.ExitAsync();
        }
        catch (Exception exception)
        {
            services.GetService<ExceptionReporter>()?.Report(exception);
        }
    }

    protected override MauiApp CreateMauiApp()
        => MauiProgram.CreateMauiApp();

    /// <summary>
    /// Keeps the system's localised title and Cmd+Q.
    /// </summary>
    private static UIMenuElement[] ReplaceQuit(UIMenuElement[] children)
    {
        UIMenuElement[] replaced = new UIMenuElement[children.Length];

        for (int i = 0; i < children.Length; i++)
        {
            UIMenuElement child = children[i];
            replaced[i] = (IsSystemQuit(child)) ? CreateQuit(child.Title) : child;
        }

        return replaced;
    }

    private static bool IsSystemQuit(UIMenuElement element)
        => (element is UICommand command) && string.Equals(command.Action?.Name, SystemQuitAction, StringComparison.Ordinal);

    private static UIKeyCommand CreateQuit(string title)
        => UIKeyCommand.Create(title, image: null, new Selector(QuitAction), QuitKey, UIKeyModifierFlags.Command, propertyList: null);
}
