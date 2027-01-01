using System;
using System.IO;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

using Tf3Drpc.Core.Constants;

namespace Tf3Drpc.Core.Services.Discord;

/// <summary>
/// Connects to Discord through a named pipe on Windows and a Unix socket elsewhere, both only when the current user owns them.
/// </summary>
/// <param name="socketDirectory">The folder of the Unix sockets, or <see langword="null"/> for the one Discord uses.</param>
internal sealed class DiscordConnector(string? socketDirectory = null) : IDiscordConnector
{
    private const string PipeDirectoryPrefix = """\\.\pipe\""";
    private readonly string? _socketDirectory = socketDirectory;

    /// <inheritdoc/>
    public int EndpointCount
        => DiscordIpcConstants.EndpointCount;

    /// <inheritdoc/>
    public async ValueTask<Stream?> ConnectAsync(int endpoint, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string name = DiscordIpcConstants.EndpointPrefix + endpoint.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // An absolute path makes the pipe client connect to that Unix socket.
        string pipeName = (OperatingSystem.IsWindows())
            ? name
            : Path.Join(_socketDirectory ?? GetSocketDirectory(Environment.GetEnvironmentVariable), name);

        // Connecting to an endpoint that does not exist waits for the whole timeout, so skip it.
        string existencePath = (OperatingSystem.IsWindows()) ? (PipeDirectoryPrefix + name) : pipeName;

        if (!File.Exists(existencePath))
            return null;

        // CurrentUserOnly refuses an endpoint that another account owns, and Identification keeps its owner from
        // impersonating the user.
        NamedPipeClientStream pipe = new
        (
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
            TokenImpersonationLevel.Identification,
            HandleInheritability.None
        );

        try
        {
            await pipe.ConnectAsync(DiscordIpcConstants.ConnectTimeoutMilliseconds, cancellationToken);

            return pipe;
        }
        catch (Exception exception) when (IsConnectFailure(exception) && !cancellationToken.IsCancellationRequested)
        {
            await pipe.DisposeAsync();

            return null;
        }
        catch (OperationCanceledException)
        {
            await pipe.DisposeAsync();

            throw;
        }
    }

    /// <summary>
    /// A variable counts only with an absolute path. A relative one would depend on the working directory.
    /// </summary>
    /// <param name="readVariable">Reads a variable of the environment.</param>
    internal static string GetSocketDirectory(Func<string, string?> readVariable)
    {
        string[] variables = ["XDG_RUNTIME_DIR", "TMPDIR", "TMP", "TEMP"];

        for (int i = 0; i < variables.Length; i++)
        {
            string? value = readVariable(variables[i]);

            if (!string.IsNullOrEmpty(value) && Path.IsPathFullyQualified(value))
                return value;
        }

        return DiscordIpcConstants.FallbackDirectory;
    }

    private static bool IsConnectFailure(Exception exception)
        => exception is IOException or TimeoutException or UnauthorizedAccessException or SocketException or ArgumentException
            or OperationCanceledException or InvalidOperationException or NotSupportedException;
}
