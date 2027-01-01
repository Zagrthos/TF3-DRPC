using System;
using System.Diagnostics.CodeAnalysis;

using CoreGraphics;

using Foundation;

using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

using Tf3Drpc.App.Constants;
using Tf3Drpc.App.Services.General;

using static Tf3Drpc.App.Platforms.MacCatalyst.ObjCRuntimeUtils;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Owns the AppKit window behind the settings window: it starts hidden, closing only hides it, and the app is in the Dock while it is open.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The service and its close target live as long as the app. The container holds it as an instance and never disposes it (2026-10-24).")]
internal sealed class MacWindowService : IWindowService
{
    private const nint CloseButton = 0;
    private const nint RegularPolicy = 0;
    private const nint AccessoryPolicy = 1;
    private const nint MoveToActiveSpace = 1 << 1;
    private const nint FullScreenAuxiliary = 1 << 8;
    private const string DockIdentifier = "com.apple.dock";
    private const string LightAppearance = "NSAppearanceNameAqua";
    private const string DarkAppearance = "NSAppearanceNameDarkAqua";
    private const string WindowUpdatedNotification = "NSWindowDidUpdateNotification";
    private readonly CloseTarget _closeTarget;
    private NSObject? _updateObserver;
    private nint _window;
    private bool _showWhenReady;

    public MacWindowService()
        => _closeTarget = new CloseTarget(this);

    public event EventHandler? Shown;

    public bool IsShown
        => _window is not 0 && GetBoolean(in _window, "isVisible");

    /// <summary>
    /// AppKit's NSApp.
    /// </summary>
    private static nint SharedApplication
        => Send(GetClass("NSApplication"), "sharedApplication");

    /// <summary>
    /// The handler for MAUI's <c language="csharp">SceneOnActivated</c> lifecycle hook, which takes over the window as soon as AppKit has created it.
    /// </summary>
    public void Attach()
    {
        if (_window is not 0 || _updateObserver is not null)
            return;

        nint window = FindSettingsWindow();

        if (window is not 0)
        {
            TakeOver(in window);

            return;
        }

        // The scene is active before AppKit creates its window. Every window posts this notification once per event loop pass.
        using NSString name = new(WindowUpdatedNotification);
        _updateObserver = NSNotificationCenter.DefaultCenter.AddObserver(name, OnWindowUpdated);
    }

    public void ShowSettings()
        => MainThread.BeginInvokeOnMainThread(ShowOnUiThread);

    /// <summary>
    /// The app's only window that can become the main window. The menu bar icon has a window of its own that can't.
    /// </summary>
    private static nint FindSettingsWindow()
    {
        nint windows = Send(SharedApplication, "windows");
        nint count = GetInteger(in windows, "count");

        for (nint i = 0; i < count; i++)
        {
            nint window = Send(in windows, "objectAtIndex:", in i);

            if (GetBoolean(in window, "canBecomeMainWindow"))
                return window;
        }

        return 0;
    }

    private void OnWindowUpdated(NSNotification notification)
    {
        nint window = notification.Object?.Handle ?? 0;

        if (window == 0 || !GetBoolean(in window, "canBecomeMainWindow") || _updateObserver is null)
            return;

        NSNotificationCenter.DefaultCenter.RemoveObserver(_updateObserver);
        _updateObserver.Dispose();
        _updateObserver = null;
        TakeOver(in window);
    }

    private void TakeOver(in nint window)
    {
        _window = Send(in window, "retain");

        // No window state to restore, and no more frame saves: UIKit writes the first frame to the app's preferences
        // before the app gets the window, but moving and resizing no longer update it.
        SendBoolean(in _window, "setRestorable:", argument: false);
        using NSString noAutosave = new(string.Empty);
        Send(in _window, "setFrameAutosaveName:", noAutosave.Handle);
        nint closeButton = Send(in _window, "standardWindowButton:", CloseButton);
        Send(in closeButton, "setTarget:", _closeTarget.Handle);
        Send(in closeButton, "setAction:", ObjCRuntime.Selector.GetHandle(CloseTarget.CloseAction));

        // The game runs in a full-screen Space of its own, and macOS doesn't switch Spaces for a menu bar app. The window
        // comes to the Space the player is on, also over the game.
        nint behaviour = GetInteger(in _window, "collectionBehavior") | MoveToActiveSpace | FullScreenAuxiliary;
        SendInteger(in _window, "setCollectionBehavior:", in behaviour);

        // The title bar is AppKit's and doesn't follow UserAppTheme. A light theme on a dark system drew a white title on it.
        ApplyAppearance();

        if (Application.Current is Application application)
            application.RequestedThemeChanged += OnRequestedThemeChanged;

        // The native title bar shows the window title. The version goes below it, as the Windows title bar shows it.
        using NSString version = new(ThisAssembly.Info.InformationalVersion);
        Send(in _window, "setSubtitle:", version.Handle);

        // Mac Catalyst ignores the start size of the MAUI window, so it is set here.
        CGSize size = new(AppConstants.SettingsWindowWidth, AppConstants.SettingsWindowHeight);
        SendSize(in _window, "setContentSize:", size);

        CenterOnPrimaryDisplay();

        if (_showWhenReady)
        {
            ShowOnUiThread();
        }
        else
        {
            Hide();
        }
    }

    internal void Hide()
    {
        Send(in _window, "orderOut:", 0);
        SetActivationPolicy(AccessoryPolicy);
    }

    /// <summary>
    /// An accessory has only the menu bar icon. A regular app is also in the Dock and in Cmd+Tab, which find its window behind another one.
    /// </summary>
    private static void SetActivationPolicy(in nint policy)
        => SendInteger(SharedApplication, "setActivationPolicy:", in policy);

    /// <summary>
    /// The Dock has no window and no menu bar, so nobody sees that it was active for a moment.
    /// </summary>
    private static void ActivateDock()
    {
        using NSString identifier = new(DockIdentifier);
        nint docks = Send(GetClass("NSRunningApplication"), "runningApplicationsWithBundleIdentifier:", identifier.Handle);
        nint dock = Send(in docks, "firstObject");
        SendInteger(in dock, "activateWithOptions:", 0);
    }

    /// <summary>
    /// As on Windows, because AppKit's own method uses the display of the active app. The first screen is the one with the menu bar.
    /// </summary>
    private void CenterOnPrimaryDisplay()
    {
        nint primary = Send(Send(GetClass("NSScreen"), "screens"), "objectAtIndex:", 0);
        CGRect display = GetRect(in primary, "visibleFrame");
        CGRect frame = GetRect(in _window, "frame");
        CGPoint origin = new(display.X + ((display.Width - frame.Width) / 2), display.Y + ((display.Height - frame.Height) / 2));
        SendPoint(in _window, "setFrameOrigin:", origin);
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
        => ApplyAppearance();

    /// <summary>
    /// The window's own appearance, so the native title bar matches the theme. Without one it follows the system.
    /// </summary>
    private void ApplyAppearance()
    {
        string? name = Application.Current?.UserAppTheme switch
        {
            AppTheme.Light => LightAppearance,
            AppTheme.Dark => DarkAppearance,
            AppTheme.Unspecified => null,
            _ => null
        };

        if (name is null)
        {
            Send(in _window, "setAppearance:", 0);

            return;
        }

        using NSString appearanceName = new(name);
        nint appearance = Send(GetClass("NSAppearance"), "appearanceNamed:", appearanceName.Handle);
        Send(in _window, "setAppearance:", in appearance);
    }

    private void ShowOnUiThread()
    {
        if (_window is 0)
        {
            _showWhenReady = true;

            return;
        }

        bool opens = !GetBoolean(in _window, "isVisible");

        if (opens)
            CenterOnPrimaryDisplay();

        SetActivationPolicy(RegularPolicy);

        // A second start activates the app while it has no menu bar of its own, and macOS shows one only when the app becomes active.
        if (opens && GetBoolean(SharedApplication, "isActive"))
            ActivateDock();

        // A menu bar app is not active on its own. Without this the window opens behind the others.
        Send(SharedApplication, "activate");
        Send(in _window, "makeKeyAndOrderFront:", 0);
        Shown?.Invoke(this, EventArgs.Empty);
    }
}
