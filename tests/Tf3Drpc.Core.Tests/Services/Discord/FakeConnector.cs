using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using Tf3Drpc.Core.Enums.Discord;
using Tf3Drpc.Core.Services.Discord;
using Tf3Drpc.Core.Utilities.Discord;

namespace Tf3Drpc.Core.Tests.Services.Discord;

internal sealed class FakeConnector(CancellationToken cancellationToken) : IDiscordConnector
{
    private readonly CancellationToken _cancellationToken = cancellationToken;

    public bool Available { get; set; } = true;

    public int EndpointCount { get; set; } = 1;

    /// <summary>
    /// Gets the endpoints that accept the connection but never answer the handshake.
    /// </summary>
    public HashSet<int> SilentEndpoints { get; } = [];

    public List<int> Endpoints { get; } = [];

    public HandshakeReply Reply { get; set; } = HandshakeReply.Ready;

    public int Calls { get; private set; }

    public List<StallableStream> Streams { get; } = [];

    public bool UseStallableStreams { get; set; }

    public bool RejectActivities { get; set; }

    public List<string> ActivityNonces { get; } = [];

    public List<FakeServer> Servers { get; } = [];

    public FakeServer Current
        => Servers[^1];

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The client owns its stream and the fake server ends live as long as the test.")]
    public ValueTask<Stream?> ConnectAsync(int endpoint, CancellationToken cancellationToken)
    {
        if (endpoint is 0)
            Calls++;

        Endpoints.Add(endpoint);

        if (!Available)
            return ValueTask.FromResult<Stream?>(null);

        ByteQueue toServer = new();
        ByteQueue toClient = new();
        PipeStream client = new(toClient, toServer);
        PipeStream serverStream = new(toServer, toClient);
        FakeServer server = new(toServer, serverStream);
        Servers.Add(server);
        HandshakeReply reply = (SilentEndpoints.Contains(endpoint)) ? HandshakeReply.Silent : Reply;
        _ = Task.Run(() => RespondToHandshakeAsync(server, reply), CancellationToken.None);

        if (!UseStallableStreams)
            return ValueTask.FromResult<Stream?>(client);

        StallableStream stallable = new(client);
        Streams.Add(stallable);

        return ValueTask.FromResult<Stream?>(stallable);
    }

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
        ReceivedFrame frame = await server.ReadFrameAsync(_cancellationToken);
        server.HandshakeBytes = DiscordFrameUtils.Encode(frame.Opcode, frame.Payload);

        switch (reply)
        {
            case HandshakeReply.Ready:
                await server.SendReadyAsync();

                if (RejectActivities)
                    await server.RejectActivitiesAsync(RecordNonce, _cancellationToken);

                break;

            case HandshakeReply.Error:
                await server.SendAsync(DiscordOpcode.Frame, "{\"cmd\":\"DISPATCH\",\"evt\":\"ERROR\",\"data\":{\"code\":4000,\"message\":\"Invalid client ID\"}}");
                break;

            case HandshakeReply.Silent:
                break;

            default:
                throw new UnreachableException($"Unexpected handshake reply {Reply}.");
        }
    }
}

internal sealed class ListLogger : ILogger<DiscordPresenceClient>
{
    public List<string> Messages { get; } = [];

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
        => null;

    public bool IsEnabled(LogLevel logLevel)
        => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (Messages)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
