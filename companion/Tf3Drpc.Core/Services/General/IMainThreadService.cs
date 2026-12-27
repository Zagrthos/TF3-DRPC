using System;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Reaches the thread of the user interface.
/// </summary>
internal interface IMainThreadService
{
    /// <summary>
    /// Runs the action on the thread of the user interface later and returns at once, from any thread.
    /// </summary>
    public void Post(Action action);
}
