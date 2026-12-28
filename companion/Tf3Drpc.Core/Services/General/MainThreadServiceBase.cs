using System;
using System.Diagnostics.CodeAnalysis;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Logging.General;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Writes a failure of the posted work to the log, because the system tells nobody about it and the app would end without a line there.
/// </summary>
internal abstract class MainThreadServiceBase(ILogger logger) : IMainThreadService
{
    private readonly ILogger _logger = logger;

    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        PostCore(() => Run(action));
    }

    /// <summary>
    /// Runs the action on the thread of the user interface, as <see cref="Post"/> promises.
    /// </summary>
    protected abstract void PostCore(Action action);

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "An exception that leaves posted work would end the process without a line in the log (2026-12-28).")]
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            _logger.PostedWorkFailed(exception);
        }
    }
}
