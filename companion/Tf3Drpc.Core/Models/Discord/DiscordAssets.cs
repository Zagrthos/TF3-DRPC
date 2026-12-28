using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordAssets
{
    [JsonPropertyName("large_image")]
    public required string LargeImage { get; init; }

    [JsonPropertyName("large_text")]
    public required string LargeText { get; init; }
}
