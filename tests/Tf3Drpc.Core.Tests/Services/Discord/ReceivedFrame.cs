using System.Text;

using Tf3Drpc.Core.Enums.Discord;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed record class ReceivedFrame
{
    public required DiscordOpcode Opcode { get; init; }

    public required byte[] Payload { get; init; }

    public string Json
        => Encoding.UTF8.GetString(Payload);
}
