using System;
using System.Threading.Tasks;

using Microsoft.Maui.ApplicationModel;

using Tf3Drpc.Core.Services.General;

namespace Tf3Drpc.App.Services.General;

/// <summary>
/// Opens addresses through the launcher of MAUI.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-12-27)
internal sealed class LinkService : ILinkService
#pragma warning restore CA1812
{
    public async Task<bool> OpenAsync(Uri address)
        => await Launcher.Default.OpenAsync(address);
}
