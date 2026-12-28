using System;

using Microsoft.Maui.ApplicationModel;

using Tf3Drpc.Core.Services.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Reaches the thread of the user interface through MAUI.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-27)
internal sealed class MainThreadService : IMainThreadService
#pragma warning restore CA1812
{
    public void Post(Action action)
        => MainThread.BeginInvokeOnMainThread(action);
}
