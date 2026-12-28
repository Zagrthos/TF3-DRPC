using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Services.Discord;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.App.Services.Discord;

/// <summary>
/// Wraps the Discord presence client of the core library.
/// </summary>
#pragma warning disable CA1812 // The container of the app creates it (2026-10-24)
internal sealed class DiscordService(TimeProvider timeProvider, ILoggerFactory loggerFactory) : IDiscordService
#pragma warning restore CA1812
{
    private readonly DiscordPresenceClient _client = new(timeProvider, loggerFactory.CreateLogger<DiscordPresenceClient>());

    public bool IsConnected
        => _client.IsConnected;

    public async Task UpdateAsync(PresenceContent? desired, CancellationToken cancellationToken)
        => await _client.UpdateAsync(desired, cancellationToken);

    public async ValueTask DisposeAsync()
        => await _client.DisposeAsync();
}
