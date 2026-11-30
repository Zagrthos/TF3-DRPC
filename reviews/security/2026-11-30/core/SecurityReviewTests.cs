using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging.Abstractions;

using Tf3Drpc.Core.Discord;
using Tf3Drpc.Core.Enums;
using Tf3Drpc.Core.GameLog;
using Tf3Drpc.Core.Monitor;
using Tf3Drpc.Core.Presence;
using Tf3Drpc.Core.Settings;
using Tf3Drpc.Core.Structs;
using Tf3Drpc.Core.Tests.Monitor;
using Tf3Drpc.Core.Translation;

using Xunit;

namespace Tf3Drpc.Core.Tests.Review;

// Security review of 2026-11-30. Each test passes when the reviewed behaviour is present, and prints what it saw.
// One class, so the tests run one after the other: two of them change process-wide environment variables.
public sealed class SecurityReviewTests
{
    private const string LogHeader = "[2026-11-29 20:15:25Z - MESSAGE  - Main Thread      - Main           ]  ";
    private static readonly string[] DirectoryVariables = ["XDG_RUNTIME_DIR", "TMPDIR", "TMP", "TEMP"];

    private static void Print(string text)
        => TestContext.Current.TestOutputHelper?.WriteLine(text);

    private static string CreateScratchDirectory()
    {
        // Short on purpose: a Unix socket path holds about 100 bytes.
        string directory = Path.Combine(Path.GetTempPath(), "sr" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(directory);

        return directory;
    }

    private static string Describe(string text)
    {
        StringBuilder builder = new();

        foreach (char c in text)
        {
            bool plain = (c is >= ' ' and <= '~');
            builder.Append(plain ? c.ToString() : string.Create(CultureInfo.InvariantCulture, $"<U+{(int)c:X4}>"));
        }

        return builder.ToString();
    }

    #region S01 and S02: the Discord endpoint is not authenticated

    private static async Task<(uint Opcode, string Json)> ReadFrameAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        byte[] header = new byte[8];
        await stream.ReadExactlyAsync(header, cancellationToken);
        uint opcode = BinaryPrimitives.ReadUInt32LittleEndian(header);
        byte[] payload = new byte[BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4))];
        await stream.ReadExactlyAsync(payload, cancellationToken);

        return (opcode, Encoding.UTF8.GetString(payload));
    }

    private static async Task WriteFrameAsync(NetworkStream stream, uint opcode, string json, CancellationToken cancellationToken)
    {
        byte[] payload = Encoding.UTF8.GetBytes(json);
        byte[] frame = new byte[8 + payload.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(frame, opcode);
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(4), (uint)payload.Length);
        payload.CopyTo(frame, 8);
        await stream.WriteAsync(frame, cancellationToken);
    }

    // S02: whatever listens on <directory>/discord-ipc-0 gets the handshake and the presence; the client checks nothing about the peer.
    [Fact]
    public async Task S02_AnyListenerOnTheSocketPath_ReceivesTheHandshakeAndThePresenceAsync()
    {
        if (OperatingSystem.IsWindows())
            return;

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string directory = CreateScratchDirectory();
        string? previous = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");

        try
        {
            Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", directory);

            using Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(Path.Combine(directory, "discord-ipc-0")));
            listener.Listen(1);

            // The stand-in for Discord: any process that owns the socket path.
            Task<(string Handshake, string Activity)> impostor = Task.Run(async () =>
            {
                using Socket accepted = await listener.AcceptAsync(cancellationToken);
                await using NetworkStream stream = new(accepted, ownsSocket: false);
                (uint _, string handshake) = await ReadFrameAsync(stream, cancellationToken);
                await WriteFrameAsync(stream, 1, """{"cmd":"DISPATCH","evt":"READY","data":{}}""", cancellationToken);
                (uint _, string activity) = await ReadFrameAsync(stream, cancellationToken);

                return (handshake, activity);
            }, cancellationToken);

            await using DiscordPresenceClient client = new(TimeProvider.System, NullLogger<DiscordPresenceClient>.Instance);
            PresenceContentStruct content = new() { Details = "My private savegame", State = "$15.6M" };
            await client.UpdateAsync(content, cancellationToken);

            (string receivedHandshake, string receivedActivity) = await impostor.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            Print("socket directory: " + directory);
            Print("impostor received handshake: " + receivedHandshake);
            Print("impostor received activity:  " + receivedActivity);

            Assert.Contains("\"client_id\":\"1559680023458484244\"", receivedHandshake, StringComparison.Ordinal);
            Assert.Contains("My private savegame", receivedActivity, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", previous);
            Directory.Delete(directory, recursive: true);
        }
    }

    // S02: without the four directory variables the socket is looked up in /tmp, which every local user can write to.
    [Fact]
    public void S02_WithoutDirectoryVariables_TheSocketIsLookedUpInTmp()
    {
        if (OperatingSystem.IsWindows())
            return;

        string?[] previous = new string?[DirectoryVariables.Length];

        for (int i = 0; i < DirectoryVariables.Length; i++)
        {
            previous[i] = Environment.GetEnvironmentVariable(DirectoryVariables[i]);
            Environment.SetEnvironmentVariable(DirectoryVariables[i], null);
        }

        try
        {
            MethodInfo method = typeof(DiscordConnector).GetMethod("GetSocketDirectory", BindingFlags.NonPublic | BindingFlags.Static)!;
            string directory = (string)method.Invoke(obj: null, parameters: null)!;
            UnixFileMode mode = File.GetUnixFileMode(directory);

            Print("socket directory without the variables: " + directory);
            Print("mode of that directory: " + mode);

            Assert.Equal("/tmp", directory);
            Assert.True(mode.HasFlag(UnixFileMode.OtherWrite));
        }
        finally
        {
            for (int i = 0; i < DirectoryVariables.Length; i++)
            {
                Environment.SetEnvironmentVariable(DirectoryVariables[i], previous[i]);
            }
        }
    }

    #endregion S01 and S02: the Discord endpoint is not authenticated

    #region S03: the status line is taken from any log writer and shown unfiltered

    private static PresenceContentStruct BuildFromLine(string line)
    {
        Assert.True(GameLogParser.TryParse(line, out GameLogEntryStruct entry));
        Assert.True(GameLogEventClassifier.TryClassify(entry, out GameLogEvent? gameEvent));
        StatusEvent status = Assert.IsType<StatusEvent>(gameEvent);

        GameStateSnapshotStruct snapshot = new() { State = GameState.Playing, Status = status.Status };
        PresenceOptionsStruct options = new()
        {
            Preset = PresencePreset.Custom,
            Templates = new PresenceTemplates() { Details = "{saveName}", State = "{saveName}", Hover = "{saveName}" }
        };

        Assert.True(PresenceBuilder.TryBuild(snapshot, CultureInfo.GetCultureInfo("en-US"), GameTexts.English, options, out PresenceContentStruct content));

        return content;
    }

    // S03: a status line needs only the prefix; the thread and the category of the header are not looked at.
    [Fact]
    public void S03_AStatusLineFromAnyThreadAndCategory_IsAccepted()
    {
        const string json = """[drpc-status] {"v":1,"saveName":"Free text from another mod","rank":15,"balance":999999999999}""";
        string[] headers =
        [
            LogHeader,
            "[2026-11-29 20:15:25Z - MESSAGE  - Simulation Threa - SomeOtherMod   ]  ",
            "[2026-11-29 20:15:25Z - WARNING  - xxxxxxxxxxxxxxxx - yyyyyyyyyyyyyyy]  ",
            "[2026-11-29 20:15:25Z - ERROR    - Load Game Pool 2 - Vulkan         ]  "
        ];

        foreach (string header in headers)
        {
            PresenceContentStruct content = BuildFromLine(header + json);
            Print(header + "-> details: " + content.Details);
            Assert.Equal("Free text from another mod", content.Details);
        }
    }

    // S03: the save name reaches the presence with its control and formatting characters.
    [Fact]
    public void S03_TheSaveName_ReachesThePresenceWithControlAndFormattingCharacters()
    {
        const string json = """[drpc-status] {"v":1,"saveName":"‮gpj.evas‬\nJoin discord.gg/example\u0007​"}""";
        PresenceContentStruct content = BuildFromLine(LogHeader + json);

        Print("details: " + Describe(content.Details));
        Print("state:   " + Describe(content.State ?? "<null>"));
        Print("hover:   " + Describe(content.LargeImageText ?? "<null>"));

        byte[] payload = Tf3Drpc.Core.Utilities.DiscordMessageUtils.BuildSetActivity(content, "nonce");
        Print("sent to Discord: " + Encoding.UTF8.GetString(payload));

        Assert.Contains('‮', content.Details);
        Assert.Contains('\n', content.Details);
        Assert.Contains('\u0007', content.Details);
        Assert.Contains("discord.gg/example", content.Details, StringComparison.Ordinal);
    }

    #endregion S03: the status line is taken from any log writer and shown unfiltered

    #region S04: the game is recognised by its process name alone

    private static string WritePreviousSessionLog(string directory)
    {
        string path = Path.Combine(directory, "stdout.txt");
        string[] lines =
        [
            "[2026-11-29 20:00:00Z - MESSAGE  - Main             - Main           ]  Application startup. Hello!",
            "[2026-11-29 20:00:09Z - MESSAGE  - Main Thread      - Main           ]  Main menu is ready",
            "[2026-11-29 20:01:00Z - MESSAGE  - Load Game Pool 2 - Main           ]  Loading game from file YesterdaysSave",
            "[2026-11-29 20:01:30Z - MESSAGE  - Main Thread      - Main           ]  Game is ready",
            """[2026-11-29 20:15:25Z - MESSAGE  - Main Thread      - Main           ]  [drpc-status] {"v":1,"saveName":"YesterdaysSave","rank":7,"year":1925,"month":3,"speedup":1}""",
            string.Empty
        ];

        // The session ended without a shutdown line, as after a crash or a killed process.
        File.WriteAllText(path, string.Join("\r\n", lines));
        File.SetLastWriteTimeUtc(path, new DateTime(2026, 11, 29, 20, 15, 25, DateTimeKind.Utc));

        return path;
    }

    private static async Task<GameStateSnapshotStruct> TickOnceAsync(string logPath, DateTimeOffset? startTime)
    {
        SettableTimeProvider clock = new() { Now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };
        FakeMonitorServices services = new()
        {
            Paths = new GamePathsStruct() { LogPath = logPath, ProfilePath = "/nowhere/profile.lua", GameDirectory = "/nowhere/game" },
            Process = new GameProcessInfoStruct() { IsRunning = true, ExecutablePath = null, StartTime = startTime }
        };
        GameMonitor monitor = new(services, services, services, services, services, services, clock, new RecordingMonitorLogger());

        _ = await monitor.TickAsync(TestContext.Current.CancellationToken);

        return services.BuiltSnapshots[^1];
    }

    // S04: the start time is the only guard against the previous session's log, and it is null for a process the user may not inspect.
    [Fact]
    public async Task S04_AProcessWithoutAStartTime_ShowsThePreviousSessionAsync()
    {
        string directory = CreateScratchDirectory();

        try
        {
            string logPath = WritePreviousSessionLog(directory);
            DateTimeOffset started = new(2026, 11, 30, 11, 59, 0, TimeSpan.Zero);

            GameStateSnapshotStruct guarded = await TickOnceAsync(logPath, started);
            GameStateSnapshotStruct unguarded = await TickOnceAsync(logPath, startTime: null);

            Print($"start time known:   state {guarded.State}, save {guarded.Status?.SaveName ?? "<none>"}");
            Print($"start time unknown: state {unguarded.State}, save {unguarded.Status?.SaveName ?? "<none>"}, year {unguarded.Status?.Year}");

            Assert.Equal(GameState.Starting, guarded.State);
            Assert.Null(guarded.Status);
            Assert.Equal(GameState.Playing, unguarded.State);
            Assert.Equal("YesterdaysSave", unguarded.Status?.SaveName);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    // S04, the precondition: a process of another account is found by its name, but its start time cannot be read; on macOS its path can.
    // launchd (process 1, owned by root) stands in for another account's process called TransportFever3.
    [Fact]
    public void S04_AProcessOfAnotherAccount_IsFoundByNameWithoutAStartTime()
    {
        if (!OperatingSystem.IsMacOS())
            return;

        System.Diagnostics.Process[] processes = System.Diagnostics.Process.GetProcessesByName("launchd");
        Print("processes found by the name launchd: " + processes.Length);
        Assert.NotEmpty(processes);

        System.Diagnostics.Process process = processes[0];

        foreach (System.Diagnostics.Process candidate in processes)
        {
            if (candidate.Id is 1)
                process = candidate;
        }

        string startTime;
        string path;

        try
        {
            startTime = process.StartTime.ToUniversalTime().ToString("u", CultureInfo.InvariantCulture);
        }
        catch (Exception exception)
        {
            startTime = "not readable (" + exception.GetType().Name + ")";
        }

        try
        {
            path = process.MainModule?.FileName ?? "<null>";
        }
        catch (Exception exception)
        {
            path = "not readable (" + exception.GetType().Name + ")";
        }

        Print($"process {process.Id}: start time {startTime}, path {path}");
    }

    // S04: the folder of the process that has the game's name supplies the game's texts, so its base.mo words the presence.
    [Fact]
    public void S04_TheFolderOfTheNamedProcess_WordsThePresence()
    {
        string decoyFolder = CreateScratchDirectory();

        try
        {
            // The app builds this path from the folder of the process called TransportFever3 (TranslationService.Load).
            string moPath = Path.Combine(decoyFolder, "base", "strings", "en", "LC_MESSAGES", "base.mo");
            Directory.CreateDirectory(Path.GetDirectoryName(moPath)!);
            File.WriteAllBytes(moPath, Tf3Drpc.Core.Tests.Translation.MoReaderTests.Build([("Manager", "Text chosen by the owner of the decoy"), ("Paused", "more of it")], bigEndian: false));

            Assert.True(MoReader.TryReadFile(moPath, out System.Collections.Generic.IReadOnlyDictionary<string, string>? entries));
            GameTexts texts = new(entries);

            Tf3Drpc.Core.Status.ModStatus status = new() { Version = 1, Rank = 8, Year = 1925, Month = 3, Speedup = 0 };
            GameStateSnapshotStruct snapshot = new() { State = GameState.Playing, Status = status, IsPaused = true };

            Assert.True(PresenceBuilder.TryBuild(snapshot, CultureInfo.GetCultureInfo("en-US"), texts, out PresenceContentStruct content));
            Print("details with the default preset: " + content.Details);
            Print("state with the default preset:   " + content.State);

            Assert.Contains("Text chosen by the owner of the decoy", content.Details, StringComparison.Ordinal);
            Assert.Contains("more of it", content.State, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(decoyFolder, recursive: true);
        }
    }

    #endregion S04: the game is recognised by its process name alone

    #region S05: the app log names the user folder and the Steam account

    // S05: the paths are logged as they are; the account folder under userdata is the Steam account ID.
    [Fact]
    public async Task S05_TheAppLog_CarriesTheUserFolderAndTheSteamAccountAsync()
    {
        const string home = "/Users/<name>";
        const string account = "123456789";
        string logPath = $"{home}/Library/Application Support/Steam/userdata/{account}/3493540/local/crash_dump/stdout.txt";

        SettableTimeProvider clock = new() { Now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };
        RecordingMonitorLogger logger = new();
        FakeMonitorServices services = new()
        {
            Paths = new GamePathsStruct()
            {
                LogPath = logPath,
                ProfilePath = $"{home}/Library/Application Support/Steam/userdata/{account}/3493540/local/profile.lua",
                GameDirectory = $"{home}/Library/Application Support/Steam/steamapps/common/Transport Fever 3"
            },
            Process = new GameProcessInfoStruct()
            {
                IsRunning = true,
                ExecutablePath = $"{home}/Library/Application Support/Steam/steamapps/common/Transport Fever 3/TransportFever3",
                StartTime = clock.Now
            }
        };
        GameMonitor monitor = new(services, services, services, services, services, services, clock, logger);

        _ = await monitor.TickAsync(TestContext.Current.CancellationToken);

        int withAccount = 0;
        int withHome = 0;

        foreach (LoggedEntry entry in logger.Entries)
        {
            Print($"{entry.Level}: {entry.Message}");
            withAccount += (entry.Message.Contains("/userdata/" + account + "/", StringComparison.Ordinal)) ? 1 : 0;
            withHome += (entry.Message.Contains(home, StringComparison.Ordinal)) ? 1 : 0;
        }

        Assert.True(withAccount >= 1);
        Assert.True(withHome >= 2);
    }

    #endregion S05: the app log names the user folder and the Steam account

    #region S06: saving the settings follows a link planted in the DATA folder

    // S06: settings.json.tmp is a fixed name that is written through a link; the link then becomes settings.json.
    [Fact]
    public void S06_SavingTheSettings_WritesThroughAPlantedLink()
    {
        string data = CreateScratchDirectory();
        string elsewhere = CreateScratchDirectory();

        try
        {
            string victim = Path.Combine(elsewhere, "victim.txt");
            File.WriteAllText(victim, "content the user wants to keep");

            string settingsPath = Path.Combine(data, "settings.json");
            File.CreateSymbolicLink(settingsPath + ".tmp", victim);

            bool saved = SettingsStore.TrySave(settingsPath, new AppSettings());
            string victimNow = File.ReadAllText(victim);
            string? linkTarget = new FileInfo(settingsPath).LinkTarget;

            Print("saved: " + saved);
            Print("victim file now starts with: " + Describe(victimNow[..Math.Min(40, victimNow.Length)]));
            Print("settings.json is a link: " + (linkTarget is not null));

            Assert.True(saved);
            Assert.StartsWith("{", victimNow, StringComparison.Ordinal);
            Assert.DoesNotContain("content the user wants to keep", victimNow, StringComparison.Ordinal);
            Assert.NotNull(linkTarget);
        }
        finally
        {
            Directory.Delete(data, recursive: true);
            Directory.Delete(elsewhere, recursive: true);
        }
    }

    #endregion S06: saving the settings follows a link planted in the DATA folder

    #region S09 and S10: found by the second reviewer

    // S09: every error frame of the peer becomes a warning in the log, whatever its size and however many arrive.
    [Fact]
    public async Task S09_ErrorFramesOfThePeer_AreLoggedWithoutALimitAsync()
    {
        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancellation.CancelAfter(TimeSpan.FromSeconds(30));
        Tf3Drpc.Core.Tests.Discord.FakeConnector connector = new(cancellation.Token);
        Tf3Drpc.Core.Tests.Discord.ListLogger logger = new();
        SettableTimeProvider clock = new() { Now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };
        await using DiscordPresenceClient client = new(connector, clock, logger, TimeSpan.FromSeconds(2));
        await client.UpdateAsync(new PresenceContentStruct() { Details = "Playing", State = "State" }, cancellation.Token);
        Assert.True(client.IsConnected);

        const int count = 300;
        string frame = "{\"evt\":\"ERROR\",\"data\":{\"code\":1,\"message\":\"line1\\n2026-11-30 00:00:00 forged line " + new string('A', 60_000) + "\"}}";

        for (int i = 0; i < count; i++)
        {
            await connector.Current.SendAsync(DiscordOpcode.Frame, frame);
        }

        long characters = 0;
        int errors = 0;
        bool lineBreakKept = false;

        while (errors < count)
        {
            await Task.Delay(20, cancellation.Token);
            errors = 0;
            characters = 0;

            lock (logger.Messages)
            {
                foreach (string message in logger.Messages)
                {
                    if (!message.StartsWith("Discord reported an error", StringComparison.Ordinal))
                        continue;

                    errors++;
                    characters += message.Length;
                    lineBreakKept |= message.Contains("\n2026-11-30 00:00:00 forged line", StringComparison.Ordinal);
                }
            }
        }

        Print($"error frames sent: {count}, warnings logged: {errors}, characters logged: {characters}");
        Print("line break of the peer kept in the log message: " + lineBreakKept);
        Print("still connected: " + client.IsConnected);

        Assert.Equal(count, errors);
        Assert.True(characters > 17_000_000);
        Assert.True(lineBreakKept);
        Assert.True(client.IsConnected);
    }

    // S10: a listener on discord-ipc-0 that never answers keeps the app away from the real Discord on discord-ipc-1.
    [Fact]
    public async Task S10_ASilentListenerOnTheFirstEndpoint_KeepsTheAppFromTheSecondAsync()
    {
        if (OperatingSystem.IsWindows())
            return;

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string directory = CreateScratchDirectory();
        string? previous = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");

        try
        {
            Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", directory);

            using Socket silent = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            silent.Bind(new UnixDomainSocketEndPoint(Path.Combine(directory, "discord-ipc-0")));
            silent.Listen(8);

            // The real Discord, which found the first name taken and listens on the second.
            using Socket real = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            real.Bind(new UnixDomainSocketEndPoint(Path.Combine(directory, "discord-ipc-1")));
            real.Listen(8);
            Task<Socket> realAccept = real.AcceptAsync(cancellationToken).AsTask();

            SettableTimeProvider clock = new() { Now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };
            await using DiscordPresenceClient client = new(new DiscordConnector(), clock, NullLogger<DiscordPresenceClient>.Instance, TimeSpan.FromMilliseconds(300));
            PresenceContentStruct content = new() { Details = "Playing", State = "State" };

            for (int attempt = 1; attempt <= 4; attempt++)
            {
                await client.UpdateAsync(content, cancellationToken);
                Print($"attempt {attempt}: connected {client.IsConnected}, real Discord reached {realAccept.IsCompleted}");
                clock.Now += TimeSpan.FromSeconds(16);
            }

            Assert.False(client.IsConnected);
            Assert.False(realAccept.IsCompleted);
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", previous);
            Directory.Delete(directory, recursive: true);
        }
    }

    // The fix proposed for S02: the pipe client of .NET takes an absolute socket path and checks the peer's user.
    [Fact]
    public async Task S02Fix_ThePipeClient_TakesAnAbsoluteSocketPathAndChecksTheUserAsync()
    {
        if (OperatingSystem.IsWindows())
            return;

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string directory = CreateScratchDirectory();

        try
        {
            string path = Path.Combine(directory, "discord-ipc-0");
            using Socket listener = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(path));
            listener.Listen(1);

            Task<byte> server = Task.Run(async () =>
            {
                using Socket accepted = await listener.AcceptAsync(cancellationToken);
                byte[] one = new byte[1];
                _ = await accepted.ReceiveAsync(one, cancellationToken);
                _ = await accepted.SendAsync(new byte[] { 42 }, cancellationToken);

                return one[0];
            }, cancellationToken);

            const System.IO.Pipes.PipeOptions options = System.IO.Pipes.PipeOptions.Asynchronous | System.IO.Pipes.PipeOptions.CurrentUserOnly;
            const System.Security.Principal.TokenImpersonationLevel level = System.Security.Principal.TokenImpersonationLevel.Identification;

            await using System.IO.Pipes.NamedPipeClientStream pipe = new(".", path, System.IO.Pipes.PipeDirection.InOut, options, level, HandleInheritability.None);
            await pipe.ConnectAsync(300, cancellationToken);
            await pipe.WriteAsync(new byte[] { 7 }, cancellationToken);
            byte[] reply = new byte[1];
            await pipe.ReadExactlyAsync(reply, cancellationToken);
            Print($"same user: connected, sent {await server}, received {reply[0]}");

            await using System.IO.Pipes.NamedPipeClientStream missing = new(".", Path.Combine(directory, "discord-ipc-1"), System.IO.Pipes.PipeDirection.InOut, options, level, HandleInheritability.None);
            System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
            Exception? failure = await Record.ExceptionAsync(() => missing.ConnectAsync(300, cancellationToken));
            Print($"missing socket: {failure?.GetType().Name} after about {watch.ElapsedMilliseconds / 100 * 100} ms");

            Assert.Equal(42, reply[0]);
            Assert.IsType<TimeoutException>(failure);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    #endregion S09 and S10: found by the second reviewer
}
