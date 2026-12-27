using System;
using System.Diagnostics.CodeAnalysis;

using Foundation;

using Microsoft.Maui.Graphics;

using Tf3Drpc.App.Services.General;

using UIKit;

namespace Tf3Drpc.App.Platforms.MacCatalyst;

/// <summary>
/// Follows "Increase contrast" of macOS. The Mac has no colours for it to give, so the program shows a set of its own.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The service and its observer live as long as the app. The container holds it as an instance and never disposes it (2026-12-28).")]
internal sealed class MacContrastService : IContrastService
{
    private readonly NSObject _observer;

    public MacContrastService()
        => _observer = UIApplication.Notifications.ObserveDarkerSystemColorsStatusDidChange((_, _) => Changed?.Invoke(this, EventArgs.Empty));

    public event EventHandler? Changed;

    public bool IsOn
        => UIAccessibility.DarkerSystemColorsEnabled;

    public Color? GetSystemColour(string name)
        => null;
}
