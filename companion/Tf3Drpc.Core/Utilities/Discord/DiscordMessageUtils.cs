using System;
using System.Text.Json;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Models.Discord;
using Tf3Drpc.Core.Serialization.General;
using Tf3Drpc.Core.Structs.Presence;

namespace Tf3Drpc.Core.Utilities.Discord;

/// <summary>
/// Builds and reads the JSON payloads of the Discord IPC protocol.
/// </summary>
internal static class DiscordMessageUtils
{
    public static byte[] BuildHandshake()
    {
        DiscordHandshake handshake = new() { Version = DiscordIpcConstants.ProtocolVersion, ClientId = DiscordIpcConstants.ApplicationId };

        return JsonSerializer.SerializeToUtf8Bytes(handshake, JsonSourceGenContext.Default.DiscordHandshake);
    }

    /// <summary>
    /// Builds a SET_ACTIVITY command. <see langword="null"/> content clears the activity.
    /// </summary>
    public static byte[] BuildSetActivity(PresenceContent? content, string nonce)
    {
        DiscordActivity? activity = null;

        if (content is PresenceContent presence)
        {
            DiscordTimestamps? timestamps = (presence.StartTimestamp is DateTimeOffset start)
                ? new DiscordTimestamps() { Start = start.ToUnixTimeMilliseconds() }
                : null;

            DiscordAssets assets = new() { LargeImage = DiscordConstants.LargeImageKey, LargeText = presence.LargeImageText ?? DiscordConstants.LargeImageText };
            DiscordButton[]? buttons = null;

            if (presence.ButtonLabel is string label)
            {
                DiscordButton button = new() { Label = label, Url = DiscordConstants.StoreUrl };
                buttons = [button];
            }

            activity = new DiscordActivity() { Details = presence.Details, State = presence.State, Timestamps = timestamps, Assets = assets, Instance = false, Buttons = buttons };
        }

        DiscordCommandArguments arguments = new() { ProcessId = Environment.ProcessId, Activity = activity };
        DiscordCommand command = new() { Command = DiscordIpcConstants.SetActivityCommand, Nonce = nonce, Arguments = arguments };

        return JsonSerializer.SerializeToUtf8Bytes(command, JsonSourceGenContext.Default.DiscordCommand);
    }

    /// <summary>
    /// Reads an incoming message. Anything that is not a JSON object of the expected shape gives <see langword="null"/>.
    /// </summary>
    public static DiscordMessage? ParseMessage(ReadOnlySpan<byte> payload)
    {
        try
        {
            return JsonSerializer.Deserialize(payload, JsonSourceGenContext.Default.DiscordMessage);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
