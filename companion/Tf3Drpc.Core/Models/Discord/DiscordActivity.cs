using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordActivity
{
    [JsonPropertyName("details")]
    public required string Details { get; init; }

    [JsonPropertyName("state")]
    public string? State { get; init; }

    [JsonPropertyName("timestamps")]
    public DiscordTimestamps? Timestamps { get; init; }

    [JsonPropertyName("assets")]
    public required DiscordAssets Assets { get; init; }

    [JsonPropertyName("instance")]
    public required bool Instance { get; init; }

    [JsonPropertyName("buttons")]
    public IReadOnlyList<DiscordButton>? Buttons { get; init; }
}
