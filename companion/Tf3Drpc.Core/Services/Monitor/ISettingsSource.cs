using Tf3Drpc.Core.Models.Settings;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Gives the current settings.
/// </summary>
internal interface ISettingsSource
{
    /// <summary>
    /// The current settings.
    /// </summary>
    public AppSettings Current { get; }
}
