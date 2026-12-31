using System;
using System.Collections.Generic;
using System.Globalization;

using Tf3Drpc.Core.Constants;
using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.GameLog;
using Tf3Drpc.Core.Structs.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Presence;

/// <summary>
/// Tests of the presence presets, which choose the details and state layout that <see cref="PresenceBuilder"/> builds for a playing game, together with <see cref="PresetCatalog"/>.
/// </summary>
public sealed class PresencePresetTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly DateTimeOffset Timer = new(2026, 10, 13, 21, 15, 24, TimeSpan.Zero);

    private static ModStatus Status(long? speedup = 1)
        => new()
        {
            Version = 1,
            Rank = 2,
            IsTycoon = true,
            Year = 1905,
            Month = 9,
            Speedup = speedup,
            Climate = "::/climates/tropical/tropical.clima",
            CompanyNumberOfLines = 44,
            CompanyRoadVehicles = 100,
            CompanyRailVehicles = 18,
            CompanyTotalStations = 74
        };

    private static PresenceContent Build(ModStatus status, PresencePreset preset, CultureInfo? culture = null, GameTexts? texts = null, long step = 0)
    {
        GameStateSnapshot snapshot = new() { State = GameState.Playing, TimerStart = Timer, Status = status, IsPaused = status.Speedup is 0 };
        bool built = PresenceBuilder.TryBuild(in snapshot, culture ?? English, texts ?? GameTexts.English, preset, step, out PresenceContent content);

        Assert.True(built);

        return content;
    }

    /// <summary>
    /// The alternating preset wraps a negative step to its last layout, which is the era.
    /// </summary>
    [Fact]
    public void AlternatingWrapsANegativeStep()
    {
        PresenceContent content = Build(Status(), PresencePreset.Alternating, step: -1);

        Assert.Equal("Year 1905 · Tropical", content.Details);
        Assert.Equal("Mechanic", content.State);
    }

    /// <summary>
    /// The alternating interval is 45 seconds.
    /// </summary>
    [Fact]
    public void AlternatingIntervalIsFortyFiveSeconds()
        => Assert.Equal(TimeSpan.FromSeconds(45), PresenceConstants.AlternatingInterval);

    /// <summary>
    /// A label of the game that contains the placeholder <c language="text">{saveName}</c> reaches the template without its braces, so it is not read as a placeholder.
    /// </summary>
    [Fact]
    public void ALabelWithAPlaceholderGetsNoBracesInTheTemplate()
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["Lines"] = "{saveName}Lines", ["Vehicles"] = "{Vehicles", ["Stations"] = "Stations}" };
        GameTexts texts = new(translations);

        Assert.Equal("saveNameLines {lines} · Vehicles {vehicles}", PresencePresets.GetDetails(PresencePreset.Network, English, texts));
        Assert.Equal("Stations {stations} · {year}", PresencePresets.GetState(PresencePreset.Network, texts));
    }

    /// <summary>
    /// A status with no data falls back to "Playing" as details, translated to "Spielt" for German.
    /// </summary>
    [Fact]
    public void EmptyDetailsFallBackToPlaying()
    {
        ModStatus empty = new() { Version = 1 };

        Assert.Equal("Playing", Build(empty, PresencePreset.Network).Details);
        Assert.Equal("Spielt", Build(empty, PresencePreset.Network, German).Details);
    }

    /// <summary>
    /// The network preset drops the vehicle count when the road and rail totals overflow a long, but keeps the lines and year.
    /// </summary>
    [Fact]
    public void NetworkWithAnUnrepresentableVehicleTotalDropsOnlyTheVehicles()
    {
        ModStatus status = new() { Version = 1, CompanyNumberOfLines = 3, CompanyRoadVehicles = long.MaxValue, CompanyRailVehicles = 1, Year = 1900 };

        PresenceContent content = Build(status, PresencePreset.Network);

        Assert.Equal("Lines 3", content.Details);
        Assert.Equal("1900", content.State);
    }

    /// <summary>
    /// The network preset drops the vehicle count when the road and rail counts (the smallest long and -1) add up to less than a long can hold, but keeps the lines.
    /// </summary>
    [Fact]
    public void NetworkWithNegativeVehicleCountsBeyondTheRangeDropsOnlyTheVehicles()
    {
        ModStatus status = new() { Version = 1, CompanyNumberOfLines = 3, CompanyRoadVehicles = long.MinValue, CompanyRailVehicles = -1 };

        Assert.Equal("Lines 3", Build(status, PresencePreset.Network).Details);
    }

    /// <summary>
    /// The network preset sums road and rail vehicles to the largest representable total, 9,223,372,036,854,775,807.
    /// </summary>
    [Fact]
    public void NetworkSumsTheLargestRepresentableTotal()
    {
        ModStatus status = new() { Version = 1, CompanyRoadVehicles = long.MaxValue - 1, CompanyRailVehicles = 1 };

        Assert.Equal("Vehicles 9,223,372,036,854,775,807", Build(status, PresencePreset.Network).Details);
    }

    /// <summary>
    /// Every preset in the catalogue has a setting value that parses back to the same preset, there are six presets, and career and alternating use their lower-case names.
    /// </summary>
    [Fact]
    public void PresetsHaveSettingValuesThatParseBack()
    {
        Assert.All(PresetCatalog.All, static preset =>
        {
            Assert.True(PresetCatalog.TryParse(PresetCatalog.ToSetting(preset), out PresencePreset parsed));
            Assert.Equal(preset, parsed);
        });

        Assert.Equal(6, PresetCatalog.All.Count);
        Assert.Equal("career", PresetCatalog.ToSetting(PresencePreset.Career));
        Assert.Equal("alternating", PresetCatalog.ToSetting(PresencePreset.Alternating));
    }

    // The game's load dialogue showed 44 lines, 74 stations and 118 vehicles for this save.
    /// <summary>
    /// The status line of a real session log produces the documented example text for the network, era and minimal presets.
    /// </summary>
    [Theory]
    [InlineData(PresencePreset.Network, "Lines 44 · Vehicles 118", "Stations 74 · 1905")]
    [InlineData(PresencePreset.Era, "Year 1905 · Tropical", "Mechanic")]
    [InlineData(PresencePreset.Minimal, "In game · 1905", null)]
    internal void RealStatusLineGivesTheDocumentedExamples(PresencePreset preset, string details, string? state)
    {
        List<TimedGameLogEvent> events = SampleFiles.ReadEvents("session.log");
        ModStatus? status = (events.Find(static timed => timed.GameEvent is StatusEvent).GameEvent as StatusEvent)?.Status;
        Assert.NotNull(status);

        PresenceContent content = Build(status, preset);

        Assert.Equal(details, content.Details);
        Assert.Equal(state, content.State);
    }
}
