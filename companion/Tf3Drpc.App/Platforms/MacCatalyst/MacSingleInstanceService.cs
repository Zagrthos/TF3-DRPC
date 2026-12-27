using System;
using System.Diagnostics.CodeAnalysis;

using Foundation;

using Microsoft.Maui.ApplicationModel;

using Tf3Drpc.App.Services.General;

using static Tf3Drpc.App.Platforms.MacCatalyst.ObjCRuntimeUtils;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Single instance per user session on macOS: a second start asks the running copy to show its settings window.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The service and its target live as long as the app. The container holds it as an instance and never disposes it (2026-10-24).")]
internal sealed class MacSingleInstanceService : ISingleInstanceService
{
    private const string ShowSettingsSuffix = ".showSettings";

    /// <summary>
    /// The codes <c language="text">aevt</c> and <c language="text">rapp</c> as numbers.
    /// </summary>
    private const uint AppleEventClass = 0x61657674;
    private const uint ReopenEventId = 0x72617070;
    private readonly ActivationTarget _target;
    private bool _reopenRegistered;

    public MacSingleInstanceService()
    {
        _target = new ActivationTarget(this);
        string? bundleId = NSBundle.MainBundle.BundleIdentifier;

        if (string.IsNullOrEmpty(bundleId))
            return;

        using NSString name = new(bundleId + ShowSettingsSuffix);
        nint center = Send(GetClass("NSDistributedNotificationCenter"), "defaultCenter");
        Send(in center, "addObserver:selector:name:object:", _target.Handle, ObjCRuntime.Selector.GetHandle(ActivationTarget.NotifyAction), name.Handle, 0);
    }

    public event EventHandler? ActivationRequested;

    /// <summary>
    /// The handler for MAUI's <c language="csharp">SceneOnActivated</c> lifecycle hook: a start of the running app from Finder or <c language="text">open</c> sends it a reopen Apple event instead of starting a process.
    /// </summary>
    public void Attach()
    {
        if (_reopenRegistered)
            return;

        _reopenRegistered = true;
        // Registered here, because a handler set at construction is replaced while the app finishes launching.
        nint manager = Send(GetClass("NSAppleEventManager"), "sharedAppleEventManager");
        Send(in manager, "setEventHandler:andSelector:forEventClass:andEventID:", _target.Handle, ObjCRuntime.Selector.GetHandle(ActivationTarget.ReopenAction), AppleEventClass, ReopenEventId);
    }

    /// <summary>
    /// Asks an older running process of this app to show its settings window. Returns true when there is one and this process should exit.
    /// </summary>
    public static bool HandOverToRunningInstance()
    {
        string? bundleId = NSBundle.MainBundle.BundleIdentifier;

        if (string.IsNullOrEmpty(bundleId))
            return false;

        int ownId = Environment.ProcessId;
        using NSString id = new(bundleId);
        nint running = Send(GetClass("NSRunningApplication"), "runningApplicationsWithBundleIdentifier:", id.Handle);
        nint count = GetInteger(in running, "count");

        for (nint i = 0; i < count; i++)
        {
            nint application = Send(in running, "objectAtIndex:", in i);
            int processId = int.CreateChecked(GetInteger(in application, "processIdentifier"));

            // Only an older process (a lower id) that still runs keeps the place, so of two starts at the same moment exactly one exits.
            if (processId >= ownId || GetBoolean(in application, "isTerminated"))
                continue;

            using NSString name = new(bundleId + ShowSettingsSuffix);
            nint center = Send(GetClass("NSDistributedNotificationCenter"), "defaultCenter");
            Send(in center, "postNotificationName:object:userInfo:deliverImmediately:", name.Handle, 0, 0, fourth: true);

            return true;
        }

        return false;
    }

    internal void RaiseActivationRequested()
        => MainThread.BeginInvokeOnMainThread(() => ActivationRequested?.Invoke(this, EventArgs.Empty));
}
