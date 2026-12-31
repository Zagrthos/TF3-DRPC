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

    private static readonly GameTexts GermanTexts = new(new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Lines"] = "Linien",
        ["Vehicles"] = "Fahrzeuge",
        ["Stations"] = "Stationen",
        ["Year"] = "Jahr",
        ["Tropical"] = "Tropisch",
        ["Mechanic"] = "Mechaniker"
    });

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
    /// The short <see cref="PresenceBuilder"/> overload without a preset builds the career layout, here "Mechanic · Tycoon" above "September 1905".
    /// </summary>
    [Fact]
    public void CareerIsTheDefaultOfTheShortOverload()
    {
        GameStateSnapshot snapshot = new() { State = GameState.Playing, TimerStart = Timer, Status = Status() };

        PresenceBuilder.TryBuild(in snapshot, English, GameTexts.English, out PresenceContent shortOverload);

        Assert.Equal(Build(Status(), PresencePreset.Career), shortOverload);
        Assert.Equal("Mechanic · Tycoon", shortOverload.Details);
        Assert.Equal("September 1905", shortOverload.State);
    }

    /// <summary>
    /// The network preset shows lines and vehicles as details and stations and the year as the state line, with the labels of the chosen language.
    /// </summary>
    [Fact]
    public void NetworkShowsLinesVehiclesStationsAndYear()
    {
        PresenceContent content = Build(Status(), PresencePreset.Network, German, GermanTexts);

        Assert.Equal("Linien 44 · Fahrzeuge 118", content.Details);
        Assert.Equal("Stationen 74 · 1905", content.State);
    }

    /// <summary>
    /// The era preset shows the year and climate as details and the rank name as the state line, in the chosen language.
    /// </summary>
    [Fact]
    public void EraShowsYearClimateAndRank()
    {
        PresenceContent content = Build(Status(), PresencePreset.Era, German, GermanTexts);

        Assert.Equal("Jahr 1905 · Tropisch", content.Details);
        Assert.Equal("Mechaniker", content.State);
    }

    /// <summary>
    /// The minimal preset says in the chosen language that a game runs, here in German.
    /// </summary>
    [Fact]
    public void MinimalShowsInGameInTheChosenLanguage()
        => Assert.Equal("Im Spiel · 1905", Build(Status(), PresencePreset.Minimal, German).Details);

    /// <summary>
    /// The minimal preset has no state line of its own, so a paused game shows the "Paused" label alone.
    /// </summary>
    [Fact]
    public void PausedMinimalShowsTheLabelAlone()
        => Assert.Equal("Paused", Build(Status(speedup: 0), PresencePreset.Minimal).State);

    /// <summary>
    /// The alternating preset starts again with the career layout after its three layouts, and a negative step wraps to the last one, the era.
    /// </summary>
    [Theory]
    [InlineData(3, "Mechanic · Tycoon", "September 1905")]
    [InlineData(4, "Lines 44 · Vehicles 118", "Stations 74 · 1905")]
    [InlineData(-1, "Year 1905 · Tropical", "Mechanic")]
    public void AlternatingCyclesByStep(long step, string details, string state)
    {
        PresenceContent content = Build(Status(), PresencePreset.Alternating, step: step);

        Assert.Equal(details, content.Details);
        Assert.Equal(state, content.State);
    }

    /// <summary>
    /// The career, network, era and minimal presets build the same content whatever the step, which only matters for the alternating preset.
    /// </summary>
    [Theory]
    [InlineData(PresencePreset.Career, 0)]
    [InlineData(PresencePreset.Network, 1)]
    [InlineData(PresencePreset.Era, 2)]
    [InlineData(PresencePreset.Minimal, 2)]
    internal void FixedPresetsIgnoreTheStep(PresencePreset preset, long step)
        => Assert.Equal(Build(Status(), preset), Build(Status(), preset, step: step));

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
    /// A paused alternating preset appends the label to whichever layout the step selects, here career, network and era for steps 0 to 2.
    /// </summary>
    [Fact]
    public void PausedOnTheAlternatingPresetFollowsTheShownLayout()
    {
        Assert.Equal("September 1905 · Paused", Build(Status(speedup: 0), PresencePreset.Alternating, step: 0).State);
        Assert.Equal("Stations 74 · 1905 · Paused", Build(Status(speedup: 0), PresencePreset.Alternating, step: 1).State);
        Assert.Equal("Mechanic · Paused", Build(Status(speedup: 0), PresencePreset.Alternating, step: 2).State);
    }

    /// <summary>
    /// A status with no data falls back to "Playing" as details in the career, network and era presets, translated to "Spielt" for German.
    /// </summary>
    [Theory]
    [InlineData(PresencePreset.Career)]
    [InlineData(PresencePreset.Network)]
    [InlineData(PresencePreset.Era)]
    internal void EmptyDetailsFallBackToPlaying(PresencePreset preset)
    {
        ModStatus empty = new() { Version = 1 };

        Assert.Equal("Playing", Build(empty, preset).Details);
        Assert.Equal("Spielt", Build(empty, preset, German).Details);
    }

    /// <summary>
    /// The minimal preset shows "In game" even for a status with no data.
    /// </summary>
    [Fact]
    public void MinimalWithoutAnyDataStillShowsInGame()
    {
        ModStatus empty = new() { Version = 1 };

        Assert.Equal("In game", Build(empty, PresencePreset.Minimal).Details);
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
    /// Every preset in the catalogue has a setting value that parses back to the same preset, there are six presets, and career, network, minimal and alternating use their lower-case names.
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
        Assert.Equal("network", PresetCatalog.ToSetting(PresencePreset.Network));
        Assert.Equal("minimal", PresetCatalog.ToSetting(PresencePreset.Minimal));
        Assert.Equal("alternating", PresetCatalog.ToSetting(PresencePreset.Alternating));
    }

    /// <summary>
    /// A missing or wrongly capitalised setting value does not parse and leaves the career preset as the result.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("Network")]
    public void UnknownSettingDoesNotParse(string? setting)
    {
        Assert.False(PresetCatalog.TryParse(setting, out PresencePreset preset));
        Assert.Equal(PresencePreset.Career, preset);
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
