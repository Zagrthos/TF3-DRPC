using System;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Services.General;

namespace Tf3Drpc.Core.Tests.Services.General;

/// <summary>
/// Runs the work at once, as MAUI does on the main thread.
/// </summary>
internal sealed class ImmediateMainThreadService(ILogger<ImmediateMainThreadService> logger) : MainThreadServiceBase(logger)
{
    protected override void PostCore(Action action)
        => action();
}
