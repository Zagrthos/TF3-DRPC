using System;
using System.Threading.Tasks;

namespace Tf3Drpc.Core.Services.General;

/// <summary>
/// Opens addresses outside the app.
/// </summary>
internal interface ILinkService
{
    /// <summary>
    /// Opens the address in the browser of the system. Returns <see langword="false"/> when no program takes it.
    /// </summary>
    public Task<bool> OpenAsync(Uri address);
}
