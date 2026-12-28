using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.App.Logging.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Writes the exceptions that nobody caught to the log.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-27)
internal sealed class ExceptionReporter(ILogger<ExceptionReporter> logger)
#pragma warning restore CA1812
{
    private readonly ILogger<ExceptionReporter> _logger = logger;

    /// <summary>
    /// Listens to the exceptions that end the process and to those of tasks that nobody awaited.
    /// </summary>
    public void Attach()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                ReportEnd(exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Report(e.Exception);
            e.SetObserved();
        };
    }

    /// <summary>
    /// Writes a failure that ends the app.
    /// </summary>
    public void ReportEnd(Exception exception)
        => _logger.UnhandledException(exception);

    /// <summary>
    /// Writes a failure after which the app keeps running.
    /// </summary>
    public void Report(Exception exception)
        => _logger.OperationFailed(exception);
}
