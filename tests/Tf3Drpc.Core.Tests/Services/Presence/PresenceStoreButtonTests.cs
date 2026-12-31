using System;
using System.Collections.Generic;
using System.Globalization;

using Tf3Drpc.Core.Enums.Game;
using Tf3Drpc.Core.Enums.Presence;
using Tf3Drpc.Core.Models.GameLog;
using Tf3Drpc.Core.Models.Settings;
using Tf3Drpc.Core.Services.Presence;
using Tf3Drpc.Core.Services.Translation;
using Tf3Drpc.Core.Structs.Game;
using Tf3Drpc.Core.Structs.Presence;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Presence;

/// <summary>
/// Tests of the store button label in the presence and of how the "New Game" save name is shown in the chosen language.
/// </summary>
public sealed class PresenceStoreButtonTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
    private static readonly DateTimeOffset Timer = new(2026, 10, 13, 21, 15, 24, TimeSpan.Zero);

    private static GameTexts Texts(string newGame)
    {
        Dictionary<string, string> translations = new(StringComparer.Ordinal) { ["New Game"] = newGame };

        return new(translations);
    }

    private static GameStateSnapshot Snapshot(GameState state, string? saveName = "Archipelago2")
    {
        ModStatus? status = (state is GameState.Playing)
            ? new ModStatus() { Version = 1, SaveName = saveName, Rank = 2, Speedup = 1 }
            : null;

        return new GameStateSnapshot() { State = state, TimerStart = Timer, Status = status };
    }

    private static PresenceContent Build(GameState state, CultureInfo culture, bool showButton)
    {
        PresenceOptions options = new() { Preset = PresencePreset.Career, ShowStoreButton = showButton };

        Assert.True(PresenceBuilder.TryBuild(Snapshot(state), culture, GameTexts.English, in options, out PresenceContent content));

        return content;
    }

    private static string RenderSaveName(string? saveName, GameTexts chosen, GameTexts gameLanguage, CultureInfo culture)
    {
        PresenceOptions options = new() { Preset = PresencePreset.Custom, Templates = new PresenceTemplates() { Details = "{saveName}" }, GameLanguageTexts = gameLanguage };

        Assert.True(PresenceBuilder.TryBuild(Snapshot(GameState.Playing, saveName), culture, chosen, in options, out PresenceContent content));

        return content.Details;
    }

    #region Store button

    /// <summary>
    /// With the store button on, the presence carries, also in the main menu, while loading and in a mission, the label "Get Transport Fever 3", or "Hol dir Transport Fever 3" in German.
    /// </summary>
    [Theory]
    [InlineData(GameState.Starting)]
    [InlineData(GameState.MainMenu)]
    [InlineData(GameState.Loading)]
    [InlineData(GameState.Mission)]
    internal void ButtonOnThePresenceCarriesTheLabelInTheChosenLanguage(GameState state)
    {
        Assert.Equal("Get Transport Fever 3", Build(state, English, showButton: true).ButtonLabel);
        Assert.Equal("Hol dir Transport Fever 3", Build(state, German, showButton: true).ButtonLabel);
    }

    /// <summary>
    /// With the store button off, the presence of every game state from starting to playing carries no label.
    /// </summary>
    [Theory]
    [InlineData(GameState.Starting)]
    [InlineData(GameState.MainMenu)]
    [InlineData(GameState.Loading)]
    [InlineData(GameState.Mission)]
    [InlineData(GameState.Playing)]
    internal void ButtonOffNoPresenceCarriesALabel(GameState state)
        => Assert.Null(Build(state, English, showButton: false).ButtonLabel);

    /// <summary>
    /// The presence preview carries the store button label when the option is on and none when it is off.
    /// </summary>
    [Fact]
    public void PreviewFollowsTheOption()
    {
        PresencePreview preview = new();

        PresenceOptions withButton = new() { Preset = PresencePreset.Career, ShowStoreButton = true };
        PresenceOptions withoutButton = new() { Preset = PresencePreset.Career };

        PresenceContent on = preview.Build(English, GameTexts.English, in withButton, out _);
        PresenceContent off = preview.Build(English, GameTexts.English, in withoutButton, out _);

        Assert.Equal("Get Transport Fever 3", on.ButtonLabel);
        Assert.Null(off.ButtonLabel);
    }

    #endregion Store button

    #region New Game

    /// <summary>
    /// A save name equal to the game's "New Game" text in the game language is shown with the "New Game" text of the chosen language, in English and French.
    /// </summary>
    [Fact]
    public void NewGameOfTheGameLanguageIsShownInTheChosenLanguage()
    {
        Assert.Equal("New Game", RenderSaveName("Neues Spiel", GameTexts.English, Texts("Neues Spiel"), English));
        Assert.Equal("Nouvelle partie", RenderSaveName("Neues Spiel", Texts("Nouvelle partie"), Texts("Neues Spiel"), CultureInfo.GetCultureInfo("fr-FR")));
    }

    /// <summary>
    /// When the game language is English, the save name "New Game" is shown with the German "Neues Spiel" of the chosen language.
    /// </summary>
    [Fact]
    public void NewGameWithAnEnglishGameLanguageIsShownInTheChosenLanguage()
        => Assert.Equal("Neues Spiel", RenderSaveName("New Game", Texts("Neues Spiel"), GameTexts.English, German));

    /// <summary>
    /// The "New Game" comparison is case-sensitive, so "neues spiel" stays as it is.
    /// </summary>
    [Fact]
    public void NewGameComparisonIsCaseSensitive()
        => Assert.Equal("neues spiel", RenderSaveName("neues spiel", GameTexts.English, Texts("Neues Spiel"), English));

    /// <summary>
    /// A missing save name gives the "Playing" fallback as details.
    /// </summary>
    [Fact]
    public void MissingSaveNameGivesThePlayingFallback()
        => Assert.Equal("Playing", RenderSaveName(saveName: null, GameTexts.English, Texts("Neues Spiel"), English));

    #endregion New Game
}
