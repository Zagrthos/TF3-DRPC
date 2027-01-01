using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Presence;

/// <summary>
/// Tests of <see cref="PresenceBuilder"/>, which turns a game state snapshot into the Discord presence text, covering each state, the rank and date line, the paused label and the length limits.
/// </summary>
public sealed class PresenceBuilderTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly CultureInfo Japanese = CultureInfo.GetCultureInfo("ja-JP");
    private static readonly DateTimeOffset Timer = new(2026, 10, 13, 21, 15, 24, TimeSpan.Zero);
    private static readonly PresenceOptions Options = new() { Preset = PresencePreset.Career };

    private static GameStateSnapshot Snapshot(GameState state, int? mission = null, ModStatus? status = null, bool? paused = null)
        => new() { State = state, MissionNumber = mission, TimerStart = Timer, Status = status, IsPaused = paused ?? (status?.Speedup is 0) };

    private static ModStatus Career(long? rank = 2, long? year = 1905, long? month = 9, long? speedup = 1)
        => new() { Version = 1, Rank = rank, Year = year, Month = month, Speedup = speedup };

    private static PresenceContent Build(in GameStateSnapshot snapshot, CultureInfo culture, GameTexts? texts = null)
    {
        bool built = PresenceBuilder.TryBuild(in snapshot, culture, texts ?? GameTexts.English, in Options, out PresenceContent content);

        Assert.True(built);

        return content;
    }

    /// <summary>
    /// A game that is not running or is closing builds no presence, so any existing presence is cleared.
    /// </summary>
    [Theory]
    [InlineData(GameState.NotRunning)]
    [InlineData(GameState.Closing)]
    internal void NotRunningAndClosingClearThePresence(GameState state)
    {
        bool built = PresenceBuilder.TryBuild(Snapshot(state), English, GameTexts.English, in Options, out PresenceContent _);

        Assert.False(built);
    }

    /// <summary>
    /// A game state outside the enum values throws <see cref="UnreachableException"/> instead of building a presence.
    /// </summary>
    [Fact]
    public void AStateOutsideTheEnumIsUnreachable()
    {
#pragma warning disable MA0181 // Only a cast makes a value outside the enum (2026-12-27)
        GameStateSnapshot snapshot = Snapshot((GameState)99);
#pragma warning restore MA0181

        Assert.Throws<UnreachableException>(() => PresenceBuilder.TryBuild(in snapshot, English, GameTexts.English, in Options, out PresenceContent _));
    }

    /// <summary>
    /// The starting and main menu states show their own localised text as details, with no state line and the timer start as the timestamp, in English and German.
    /// </summary>
    [Theory]
    [InlineData("en-US", "Starting the game", "In the main menu")]
    [InlineData("de-DE", "Spiel wird gestartet", "Im Hauptmenü")]
    public void StartingAndMainMenuUseOwnTexts(string culture, string starting, string mainMenu)
    {
        CultureInfo info = CultureInfo.GetCultureInfo(culture);

        PresenceContent first = Build(Snapshot(GameState.Starting), info);
        PresenceContent second = Build(Snapshot(GameState.MainMenu), info);

        Assert.Equal(starting, first.Details);
        Assert.Null(first.State);
        Assert.Equal(Timer, first.StartTimestamp);
        Assert.Equal(mainMenu, second.Details);
        Assert.Null(second.State);
        Assert.Equal(Timer, second.StartTimestamp);
    }

    /// <summary>
    /// The loading state shows the game's own "Loading..." label, translated when the game texts provide a translation.
    /// </summary>
    [Fact]
    public void LoadingUsesTheGameLabel()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Loading..."] = "Laden..." };
        GameTexts german = new(translations);

        Assert.Equal("Loading...", Build(Snapshot(GameState.Loading), English).Details);
        Assert.Equal("Laden...", Build(Snapshot(GameState.Loading), German, german).Details);
    }

    /// <summary>
    /// A mission shows the campaign label and the mission name from the game texts, with the timer start as the timestamp.
    /// </summary>
    [Fact]
    public void MissionShowsCampaignAndName()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal)
        {
            ["Campaign"] = "Kampagne",
            ["MISSION_01_NAME"] = "Mardi Gras retten"
        };
        GameTexts german = new(translations);

        Assert.Equal("Campaign · Saving Mardi Gras", Build(Snapshot(GameState.Mission, 1), English).Details);
        Assert.Equal("Kampagne · Mardi Gras retten", Build(Snapshot(GameState.Mission, 1), German, german).Details);
        Assert.Equal(Timer, Build(Snapshot(GameState.Mission, 1), English).StartTimestamp);
    }

    /// <summary>
    /// A mission with no number, or with a number that has no mission name (0 and 9), shows only the campaign label and no state line.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(9)]
    public void MissionWithoutKnownNumberShowsOnlyCampaign(int? mission)
    {
        PresenceContent content = Build(Snapshot(GameState.Mission, mission), English);

        Assert.Equal("Campaign", content.Details);
        Assert.Null(content.State);
    }

    /// <summary>
    /// Playing without a mod status shows the text "Playing" with no state line and the timer start as the timestamp.
    /// </summary>
    [Fact]
    public void PlayingWithoutStatusUsesOwnText()
    {
        PresenceContent content = Build(Snapshot(GameState.Playing), English);

        Assert.Equal("Playing", content.Details);
        Assert.Null(content.State);
        Assert.Equal(Timer, content.StartTimestamp);
    }

    /// <summary>
    /// In design A the career shows the translated rank name as details and the culture-formatted month and year as the state line, for English, German and Japanese.
    /// </summary>
    [Theory]
    [InlineData("en-US", "Mechanic", "September 1905")]
    [InlineData("de-DE", "Mechaniker", "September 1905")]
    [InlineData("ja-JP", "Mechaniker", "1905年9月")]
    public void DesignAShowsRankAndDate(string culture, string rankName, string date)
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Mechanic"] = rankName };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career()), CultureInfo.GetCultureInfo(culture), texts);

        Assert.Equal(rankName, content.Details);
        Assert.Equal(date, content.State);
        Assert.Equal(Timer, content.StartTimestamp);
    }

    /// <summary>
    /// In design A the game mode is appended to the rank name in the language of the game texts, each mode has its own name, and the map editor comes before the other modes.
    /// </summary>
    [Fact]
    public void DesignAAppendsTheModeByPriority()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Map Editor"] = "Karteneditor" };
        ModStatus status = Career() with { IsMapEditor = true, IsSandbox = true, IsTycoon = true };
        ModStatus editor = Career() with { IsMapEditor = true };
        ModStatus sandbox = Career() with { IsSandbox = true };

        Assert.Equal("Mechanic · Map Editor", Build(Snapshot(GameState.Playing, status: status), English).Details);
        Assert.Equal("Mechanic · Karteneditor", Build(Snapshot(GameState.Playing, status: status), German, new GameTexts(translations)).Details);
        Assert.Equal("Mechanic · Map Editor", Build(Snapshot(GameState.Playing, status: editor), English).Details);
        Assert.Equal("Mechanic · Sandbox Mode", Build(Snapshot(GameState.Playing, status: sandbox), English).Details);
    }

    /// <summary>
    /// In design A without a usable rank (missing, 0 or 16) the details show the mode name or "Playing", localised for German.
    /// </summary>
    [Fact]
    public void DesignAWithoutRankShowsTheModeOrPlaying()
    {
        ModStatus sandbox = Career(rank: null) with { IsSandbox = true };

        Assert.Equal("Sandbox Mode", Build(Snapshot(GameState.Playing, status: sandbox), English).Details);
        Assert.Equal("Playing", Build(Snapshot(GameState.Playing, status: Career(rank: null)), English).Details);
        Assert.Equal("Playing", Build(Snapshot(GameState.Playing, status: Career(rank: 0)), English).Details);
        Assert.Equal("Playing", Build(Snapshot(GameState.Playing, status: Career(rank: 16)), English).Details);
        Assert.Equal("Spielt", Build(Snapshot(GameState.Playing, status: Career(rank: null)), German).Details);
    }

    /// <summary>
    /// In design A rank 1 is shown as "Junior" and rank 15 as "Tycoon", the two ends of the valid range.
    /// </summary>
    [Fact]
    public void DesignARanksOneAndFifteenWork()
    {
        Assert.Equal("Junior", Build(Snapshot(GameState.Playing, status: Career(rank: 1)), English).Details);
        Assert.Equal("Tycoon", Build(Snapshot(GameState.Playing, status: Career(rank: 15)), English).Details);
    }

    /// <summary>
    /// In design A a missing month or an out-of-range year (0, 10000) or month (0, 13) leaves the state line empty while the rank name is still shown.
    /// </summary>
    [Theory]
    [InlineData(1905, null)]
    [InlineData(0, 9)]
    [InlineData(10000, 9)]
    [InlineData(1905, 0)]
    [InlineData(1905, 13)]
    public void DesignAWithMissingOrInvalidDateHasNoState(int? year, int? month)
    {
        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career(year: year, month: month)), English);

        Assert.Equal("Mechanic", content.Details);
        Assert.Null(content.State);
    }

    /// <summary>
    /// In design A a status flagged as stale is shown as paused even though its speed-up is still 4.
    /// </summary>
    [Fact]
    public void DesignAStaleStatusIsShownAsPaused()
    {
        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career(speedup: 4), paused: true), English);

        Assert.Equal("Mechanic", content.Details);
        Assert.Equal("September 1905 \u00B7 Paused", content.State);
    }

    /// <summary>
    /// In design A a speed-up of 0 appends the localised "Paused" label to the date, or shows it alone without a date, while a running or unknown speed-up leaves the date unchanged.
    /// </summary>
    [Fact]
    public void DesignAPausedAppendsTheLabel()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Paused"] = "Pausiert" };
        GameTexts german = new(translations);

        PresenceContent paused = Build(Snapshot(GameState.Playing, status: Career(speedup: 0)), English);
        PresenceContent pausedGerman = Build(Snapshot(GameState.Playing, status: Career(speedup: 0)), German, german);
        PresenceContent pausedJapanese = Build(Snapshot(GameState.Playing, status: Career(speedup: 0)), Japanese);
        PresenceContent pausedWithoutDate = Build(Snapshot(GameState.Playing, status: Career(year: null, speedup: 0)), English);
        PresenceContent running = Build(Snapshot(GameState.Playing, status: Career(speedup: 4)), English);
        PresenceContent unknownSpeed = Build(Snapshot(GameState.Playing, status: Career(speedup: null)), English);

        Assert.Equal("September 1905 · Paused", paused.State);
        Assert.Equal("September 1905 · Pausiert", pausedGerman.State);
        Assert.Equal("1905年9月 · Paused", pausedJapanese.State);
        Assert.Equal("Paused", pausedWithoutDate.State);
        Assert.Equal("September 1905", running.State);
        Assert.Equal("September 1905", unknownSpeed.State);
    }

    /// <summary>
    /// Details longer than the 128-character limit are cut to exactly 128 characters and end with an ellipsis.
    /// </summary>
    [Fact]
    public void LongDetailsAreShortenedWithAnEllipsis()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["MISSION_01_NAME"] = new string('x', 300) };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Mission, 1), English, texts);

        Assert.Equal(128, content.Details.Length);
        Assert.EndsWith("…", content.Details, StringComparison.Ordinal);
    }

    /// <summary>
    /// Text of exactly 128 characters is kept whole, with no ellipsis added.
    /// </summary>
    [Fact]
    public void TextExactlyAtTheLimitIsKept()
    {
        string name = new('x', 128 - "Campaign · ".Length);
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["MISSION_01_NAME"] = name };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Mission, 1), English, texts);

        Assert.Equal(128, content.Details.Length);
        Assert.DoesNotContain("…", content.Details, StringComparison.Ordinal);
    }

    /// <summary>
    /// Shortening an over-long text never splits a surrogate pair, so the result has no lone surrogates and stays within 128 characters.
    /// </summary>
    [Fact]
    public void ShorteningDoesNotCutSurrogatePairs()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Mechanic"] = new string('x', 126) + "\U0001F600\U0001F600" };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career()), English, texts);

        Assert.StartsWith(new string('x', 126), content.Details, StringComparison.Ordinal);
        Assert.EndsWith("…", content.Details, StringComparison.Ordinal);
        Assert.True(content.Details.Length is <= 128);
        AssertNoLoneSurrogates(content.Details);
    }

    /// <summary>
    /// Shortening an over-long text never splits a text element, so a base letter and its combining accent are cut together.
    /// </summary>
    [Fact]
    public void ShorteningKeepsTextElementsWhole()
    {
        string accented = string.Concat(Enumerable.Repeat("é", 100));
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Mechanic"] = accented };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career()), English, texts);

        string withoutEllipsis = content.Details[..^1];
        Assert.True(content.Details.Length is <= 128);
        Assert.Equal(0, withoutEllipsis.Length % 2);
        Assert.EndsWith("́", withoutEllipsis, StringComparison.Ordinal);
    }

    /// <summary>
    /// A state line longer than the 128-character limit is also cut to exactly 128 characters and ends with an ellipsis.
    /// </summary>
    [Fact]
    public void LongStateIsShortenedToo()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Paused"] = new string('p', 200) };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career(speedup: 0)), English, texts);

        Assert.NotNull(content.State);
        Assert.Equal(128, content.State.Length);
        Assert.EndsWith("…", content.State, StringComparison.Ordinal);
    }

    /// <summary>
    /// Details of a single character are padded with a space to the two-character minimum Discord requires.
    /// </summary>
    [Fact]
    public void ShortDetailsArePaddedToTwoCharacters()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Mechanic"] = "X" };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career()), English, texts);

        Assert.Equal("X\u00A0", content.Details);
    }

    /// <summary>
    /// A state line shorter than two characters is dropped, leaving no state.
    /// </summary>
    [Fact]
    public void ShortStateIsDropped()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Paused"] = "p" };
        GameTexts texts = new(translations);

        PresenceContent content = Build(Snapshot(GameState.Playing, status: Career(year: null, speedup: 0)), English, texts);

        Assert.Equal("Mechanic", content.Details);
        Assert.Null(content.State);
    }

    private static void AssertNoLoneSurrogates(string text)
    {
        int highSurrogates = 0;
        int lowSurrogates = 0;

        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]))
            {
                highSurrogates++;
                Assert.True((i + 1 < text.Length) && char.IsLowSurrogate(text[i + 1]));
            }
            else if (char.IsLowSurrogate(text[i]))
            {
                lowSurrogates++;
                Assert.True((i is > 0) && char.IsHighSurrogate(text[i - 1]));
            }
        }

        Assert.Equal(highSurrogates, lowSurrogates);
    }
}
