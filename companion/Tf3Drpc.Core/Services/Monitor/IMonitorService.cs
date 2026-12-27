using System;
using System.Threading.Tasks;

using Tf3Drpc.Core.Structs.Monitor;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// The one background loop that follows the game and updates Discord.
/// </summary>
internal interface IMonitorService : IAsyncDisposable
{
    /// <summary>
    /// The latest status, which is also available before the first tick.
    /// </summary>
    public AppStatus Status { get; }

    /// <summary>
    /// Starts the loop.
    /// </summary>
    public void Start();

    /// <summary>
    /// Stops the loop and waits for it.
    /// </summary>
    public Task StopAsync();
}
