using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Services.Monitor;

/// <summary>
/// Takes the desired presence and tells whether Discord is connected.
/// </summary>
internal interface IPresenceSink
{
    /// <summary>
    /// Tells whether Discord is connected.
    /// </summary>
    public bool IsConnected { get; }

    /// <summary>
    /// Brings the presence in line with the desired content. <see langword="null"/> clears it.
    /// </summary>
    public Task UpdateAsync(PresenceContent? desired, CancellationToken cancellationToken);
}
