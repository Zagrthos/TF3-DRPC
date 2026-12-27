using System;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Makes sure only one instance runs. A second start hands over to the first.
/// </summary>
internal interface ISingleInstanceService
{
    /// <summary>
    /// Raised in the running instance when another start was redirected to it.
    /// </summary>
    public event EventHandler? ActivationRequested;
}
