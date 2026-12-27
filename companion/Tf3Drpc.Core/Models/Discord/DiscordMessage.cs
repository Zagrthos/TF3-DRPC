using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordMessage
{
    [JsonPropertyName("cmd")]
    public string? Command { get; init; }

    [JsonPropertyName("evt")]
    public string? Event { get; init; }

    [JsonPropertyName("nonce")]
    public string? Nonce { get; init; }

    [JsonPropertyName("data")]
    public DiscordMessageData? Data { get; init; }
}
