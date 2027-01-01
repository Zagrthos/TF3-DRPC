using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Enums.Discord;
using Tf3Drpc.Core.Services.Discord;
using Tf3Drpc.Core.Utilities.Discord;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed class FakeConnector(CancellationToken cancellationToken) : IDiscordConnector, IAsyncDisposable
{
    private readonly CancellationToken _cancellationToken = cancellationToken;
    private readonly List<Task> _handshakes = [];

    public bool Available { get; set; } = true;
    public int EndpointCount { get; set; } = 1;

    /// <summary>
    /// Gets the endpoints that accept the connection but never answer the handshake.
    /// </summary>
    public HashSet<int> SilentEndpoints { get; } = [];
    public List<int> Endpoints { get; } = [];
    public HandshakeReply Reply { get; set; } = HandshakeReply.Ready;
    public int Calls { get; private set; }
    public List<FakeStallableStream> Streams { get; } = [];
    public bool UseStallableStreams { get; set; }
    public bool RejectActivities { get; set; }
    public List<string> ActivityNonces { get; } = [];
    public List<FakeServer> Servers { get; } = [];

    public FakeServer Current
        => Servers[^1];

    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The client owns its stream and the fake server ends live as long as the test (2026-10-24).")]
    public ValueTask<Stream?> ConnectAsync(int endpoint, CancellationToken cancellationToken)
    {
        if (endpoint is 0)
            Calls++;

        Endpoints.Add(endpoint);

        if (!Available)
            return ValueTask.FromResult<Stream?>(null);

        ByteQueue toServer = new();
        ByteQueue toClient = new();
        FakePipeStream client = new(toClient, toServer);
        FakePipeStream serverStream = new(toServer, toClient);
        FakeServer server = new(toServer, serverStream);
        Servers.Add(server);
        HandshakeReply reply = (SilentEndpoints.Contains(endpoint)) ? HandshakeReply.Silent : Reply;
        _handshakes.Add(Task.Run(async () => await RespondToHandshakeAsync(server, reply), CancellationToken.None));

        if (!UseStallableStreams)
            return ValueTask.FromResult<Stream?>(client);

        FakeStallableStream stallable = new(client);
        Streams.Add(stallable);

        return ValueTask.FromResult<Stream?>(stallable);
    }

    /// <summary>
    /// Waits for every handshake that was started. Cancel the token of the connector first, or one that still reads never ends.
    /// </summary>
    public async ValueTask DisposeAsync()
        => await Task.WhenAll(_handshakes);

    private void RecordNonce(string nonce)
    {
        lock (ActivityNonces)
        {
            ActivityNonces.Add(nonce);
        }
    }

    public int ActivityCount
    {
        get
        {
            lock (ActivityNonces)
            {
                return ActivityNonces.Count;
            }
        }
    }

    private async Task RespondToHandshakeAsync(FakeServer server, HandshakeReply reply)
    {
        try
        {
            await ReplyToHandshakeAsync(server, reply);
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // The test ended or the client gave up the connection.
        }
    }

    private async Task ReplyToHandshakeAsync(FakeServer server, HandshakeReply reply)
    {
        ReceivedFrame frame = await server.ReadFrameAsync(_cancellationToken);
        server.HandshakeBytes = DiscordFrameUtils.Encode(frame.Opcode, frame.Payload);

        switch (reply)
        {
            case HandshakeReply.Ready:
                await server.SendReadyAsync();

                if (RejectActivities)
                    await server.RejectActivitiesAsync(RecordNonce, _cancellationToken);

                break;

            case HandshakeReply.PingThenReady:
                await server.SendAsync(DiscordOpcode.Ping, """{"n":7}""");
                await server.SendReadyAsync();
                break;

            case HandshakeReply.Error:
                await server.SendAsync(DiscordOpcode.Frame, """{"cmd":"DISPATCH","evt":"ERROR","data":{"code":4000,"message":"Invalid client ID"}}""");
                break;

            case HandshakeReply.Silent:
                break;

            default:
                throw new UnreachableException($"Unexpected handshake reply {Reply}.");
        }
    }
}
