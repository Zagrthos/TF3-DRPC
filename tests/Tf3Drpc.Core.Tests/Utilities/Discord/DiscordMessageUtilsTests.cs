using System;
using System.Text;
using System.Text.Json;

using Tf3Drpc.Core.Structs.Presence;
using Tf3Drpc.Core.Utilities.Discord;

using Xunit;

namespace Tf3Drpc.Core.Tests.Utilities.Discord;

/// <summary>
/// Tests of the SET_ACTIVITY frame built by <see cref="Tf3Drpc.Core.Utilities.Discord.DiscordMessageUtils"/>, covering the store button, the hover text and the clear payload.
/// </summary>
public sealed class DiscordMessageUtilsTests
{
    private static JsonElement Activity(in PresenceContent content, out string json)
    {
        json = Encoding.UTF8.GetString(DiscordMessageUtils.BuildSetActivity(content, "nonce"));
        using JsonDocument document = JsonDocument.Parse(json);

        return document.RootElement.GetProperty("args").GetProperty("activity").Clone();
    }

    /// <summary>
    /// A presence with a button label produces a frame whose single button carries that label and the Transport Fever 3 Steam store URL.
    /// </summary>
    [Fact]
    public void WithALabelTheFrameCarriesTheStoreButton()
    {
        PresenceContent content = new() { Details = "Test", ButtonLabel = "Hol dir Transport Fever 3" };

        JsonElement activity = Activity(in content, out string json);

        Assert.Contains("\"buttons\":[{\"label\":\"Hol dir Transport Fever 3\",\"url\":\"https://store.steampowered.com/app/3493540\"}]", json, StringComparison.Ordinal);
        Assert.Equal(1, activity.GetProperty("buttons").GetArrayLength());
    }

    /// <summary>
    /// A presence without a button label produces a frame that contains no buttons key at all.
    /// </summary>
    [Fact]
    public void WithoutALabelTheFrameHasNoButtonsKey()
    {
        PresenceContent content = new() { Details = "Test" };

        JsonElement activity = Activity(in content, out string json);

        Assert.DoesNotContain("buttons", json, StringComparison.Ordinal);
        Assert.False(activity.TryGetProperty("buttons", out _));
    }

    /// <summary>
    /// The hover text becomes the large image text of the activity, whose image is "cover".
    /// </summary>
    [Fact]
    public void SetActivityPutsTheHoverTextIntoLargeText()
    {
        PresenceContent content = new() { Details = "Mechanic", LargeImageText = "Archipelago2 in 1905" };

        byte[] payload = DiscordMessageUtils.BuildSetActivity(content, "nonce");
        using JsonDocument document = JsonDocument.Parse(payload);
        JsonElement assets = document.RootElement.GetProperty("args").GetProperty("activity").GetProperty("assets");

        Assert.Equal("Archipelago2 in 1905", assets.GetProperty("large_text").GetString());
        Assert.Equal("cover", assets.GetProperty("large_image").GetString());
    }
}
