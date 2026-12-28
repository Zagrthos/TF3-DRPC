using System;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Tf3Drpc.Core.Services.General;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.General;

/// <summary>
/// Tests of <see cref="MainThreadServiceBase"/> with a service that runs the work at once.
/// </summary>
public sealed class MainThreadServiceBaseTests
{
    private readonly FakeLogger<ImmediateMainThreadService> _mockLogger = new();

    /// <summary>
    /// A failure of the work goes to the log as an error and not to the caller. The next work runs once and writes nothing to the log.
    /// </summary>
    [Fact]
    public void AFailureIsLoggedAndTheNextWorkRuns()
    {
        InvalidOperationException failure = new("deliberate");
        ImmediateMainThreadService service = new(_mockLogger);
        int runs = 0;

        service.Post(() => throw failure);
        service.Post(() => runs++);

        Assert.Same(failure, _mockLogger.LatestRecord.Exception);
        Assert.Equal(LogLevel.Error, _mockLogger.LatestRecord.Level);
        Assert.Equal(1, _mockLogger.Collector.Count);
        Assert.Equal(1, runs);
    }
}
