using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Services.Discord;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Discord;

/// <summary>
/// Tests of <see cref="DiscordConnector"/> against real Unix sockets in a scratch folder. Windows pipes are not covered.
/// </summary>
public sealed class DiscordConnectorTests : IDisposable
{
    private readonly string _directory = Path.Join(Path.GetTempPath(), "drpc-" + Guid.NewGuid().ToString("N")[..8]);

    /// <summary>
    /// Creates the scratch folder of the sockets.
    /// </summary>
    public DiscordConnectorTests()
        => Directory.CreateDirectory(_directory);

    /// <inheritdoc/>
    public void Dispose()
        => Directory.Delete(_directory, recursive: true);

    private static CancellationToken Token
        => TestContext.Current.CancellationToken;

    /// <summary>
    /// A socket of the current user is connected through the owner-checking pipe client, and bytes pass both ways.
    /// </summary>
    [Fact]
    public async Task ASocketOfTheCurrentUserIsConnectedAsync()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows uses named pipes, not Unix sockets.");

        using Socket listener = Listen("discord-ipc-0");
        Task<byte> server = Task.Run
        (
            async () =>
            {
                using Socket accepted = await listener.AcceptAsync(Token);
                byte[] received = new byte[1];
                _ = await accepted.ReceiveAsync(received, Token);
                _ = await accepted.SendAsync("*"u8.ToArray(), Token);

                return received[0];
            },
            Token
        );

        await using Stream? stream = await new DiscordConnector(_directory).ConnectAsync(0, Token);

        Assert.NotNull(stream);
        await stream.WriteAsync(new byte[] { 7 }, Token);
        byte[] reply = new byte[1];
        await stream.ReadExactlyAsync(reply, Token);
        Assert.Equal(7, await server);
        Assert.Equal("*"u8[0], reply[0]);
    }

    /// <summary>
    /// An endpoint without a socket gives no stream.
    /// </summary>
    [Fact]
    public async Task AMissingSocketGivesNoStreamAsync()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows uses named pipes, not Unix sockets.");

        await using Stream? stream = await new DiscordConnector(_directory).ConnectAsync(1, Token);

        Assert.Null(stream);
    }

    /// <summary>
    /// A socket file that nothing listens on any more, as a crashed Discord leaves it, gives no stream.
    /// </summary>
    [Fact]
    public async Task AStaleSocketGivesNoStreamAsync()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows uses named pipes, not Unix sockets.");

        Listen("discord-ipc-2").Dispose();

        await using Stream? stream = await new DiscordConnector(_directory).ConnectAsync(2, Token);

        Assert.Null(stream);
    }

    /// <summary>
    /// The sockets are in the folder of the first variable that holds an absolute path, which is <c language="text">TMPDIR</c> on a Mac, and in the fixed folder when none does.
    /// </summary>
    [Theory]
    [InlineData("/run/first", "/folders/second", "/run/first")]
    [InlineData(null, "/folders/second", "/folders/second")]
    [InlineData("relative", "/folders/second", "/folders/second")]
    [InlineData("", null, DiscordIpcConstants.FallbackDirectory)]
    public void TheSocketFolderComesFromTheFirstAbsoluteVariable(string? runtimeDirectory, string? temporaryDirectory, string expected)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows uses named pipes, not Unix sockets.");

        Dictionary<string, string?> variables = new(StringComparer.Ordinal) { ["XDG_RUNTIME_DIR"] = runtimeDirectory, ["TMPDIR"] = temporaryDirectory };

        Assert.Equal(expected, DiscordConnector.GetSocketDirectory(name => variables.GetValueOrDefault(name)));
    }

    private Socket Listen(string name)
    {
        Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(Path.Join(_directory, name)));
        listener.Listen(1);

        return listener;
    }
}
