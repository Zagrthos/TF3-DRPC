using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordTimestamps
{
    [JsonPropertyName("start")]
    public required long Start { get; init; }
}
