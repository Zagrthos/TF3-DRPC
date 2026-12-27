using System.Text.Json.Serialization;

namespace Tf3Drpc.Core.Models.Discord;

internal sealed record class DiscordCommand
{
    [JsonPropertyName("cmd")]
    public required string Command { get; init; }

    [JsonPropertyName("nonce")]
    public required string Nonce { get; init; }

    [JsonPropertyName("args")]
    public required DiscordCommandArguments Arguments { get; init; }
}
