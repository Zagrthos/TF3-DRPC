using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordMessageData
{
    [JsonPropertyName("code")]
    public int? Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
