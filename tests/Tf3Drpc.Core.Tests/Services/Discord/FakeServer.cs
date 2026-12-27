using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Enums.Discord;
using Tf3Drpc.Core.Utilities.Discord;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed class FakeServer(ByteQueue incoming, PipeStream stream)
{
    private readonly ByteQueue _incoming = incoming;
    private readonly PipeStream _stream = stream;

    public byte[]? HandshakeBytes { get; set; }

    public bool HasPendingInput
        => _incoming.Count is > 0;

    public async Task<ReceivedFrame> ReadFrameAsync(CancellationToken cancellationToken)
    {
        byte[] header = new byte[8];
        await _stream.ReadExactlyAsync(header, cancellationToken);
        uint opcode = BitConverter.ToUInt32(header, 0);
        uint length = BitConverter.ToUInt32(header, 4);
        byte[] payload = new byte[length];
        await _stream.ReadExactlyAsync(payload, cancellationToken);

        return new ReceivedFrame() { Opcode = (DiscordOpcode)opcode, Payload = payload };
    }

    public Task SendAsync(DiscordOpcode opcode, string json)
        => SendRawAsync(DiscordFrameUtils.Encode(opcode, Encoding.UTF8.GetBytes(json)));

    public async Task SendRawAsync(byte[] bytes)
        => await _stream.WriteAsync(bytes, TestContext.Current.CancellationToken);

    public async Task RejectActivitiesAsync(Action<string> onActivity, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                ReceivedFrame frame = await ReadFrameAsync(cancellationToken);

                if (frame.Opcode is not DiscordOpcode.Frame)
                    continue;

                using JsonDocument document = JsonDocument.Parse(frame.Payload);
                string? nonce = document.RootElement.GetProperty("nonce").GetString();

                if (nonce is null)
                    continue;

                onActivity(nonce);
                await SendAsync
                (
                    DiscordOpcode.Frame,
                    "{\"cmd\":\"SET_ACTIVITY\",\"evt\":\"ERROR\",\"data\":{\"code\":4000,\"message\":\"Rejected\"},\"nonce\":\"" + nonce + "\"}"
                );
            }
        }
        catch (Exception exception) when (exception is EndOfStreamException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The test ended or the connection was closed.
        }
    }

    public Task SendReadyAsync()
        => SendAsync(DiscordOpcode.Frame, "{\"cmd\":\"DISPATCH\",\"evt\":\"READY\",\"data\":{\"v\":1,\"user\":{\"id\":\"1\"}},\"nonce\":null}");

    public void Close()
        => _stream.Dispose();

    // Breaks only the client's writes. Its read loop keeps waiting, so the next send is what fails.
    public void CloseInput()
        => _incoming.Close();
}
