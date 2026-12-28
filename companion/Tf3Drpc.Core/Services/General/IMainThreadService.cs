using System;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Reaches the thread of the user interface.
/// </summary>
internal interface IMainThreadService
{
    /// <summary>
    /// Runs the action at once on the thread of the user interface, and queues it for that thread from any other one. A failure of the action goes to the log and never to the caller.
    /// </summary>
    public void Post(Action action);
}
