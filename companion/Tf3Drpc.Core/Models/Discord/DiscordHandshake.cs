using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordHandshake
{
    [JsonPropertyName("v")]
    public required int Version { get; init; }

    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }
}
