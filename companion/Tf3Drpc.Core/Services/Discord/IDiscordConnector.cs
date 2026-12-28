using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Tf3Drpc.Core.Services.Discord;

/// <summary>
/// Opens a duplex stream to one of the endpoints of the running Discord client.
/// </summary>
internal interface IDiscordConnector
{
    /// <summary>
    /// Gets the number of endpoints, tried from 0 upwards.
    /// </summary>
    public int EndpointCount { get; }

    /// <summary>
    /// Returns a connected stream to the endpoint, or <see langword="null"/> if nothing of the current user listens there.
    /// </summary>
    public ValueTask<Stream?> ConnectAsync(int endpoint, CancellationToken cancellationToken);
}
