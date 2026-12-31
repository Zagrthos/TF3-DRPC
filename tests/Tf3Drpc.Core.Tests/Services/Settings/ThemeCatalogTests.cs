using System.Collections.Generic;

using Tf3Drpc.Core.Enums.Settings;
using Tf3Drpc.Core.Enums.Translation;
using Tf3Drpc.Core.Services.Settings;

using Xunit;

namespace Tf3Drpc.Core.Tests.Services.Settings;

/// <summary>
/// Tests of <see cref="ThemeCatalog"/>, covering the theme list, the setting strings and the display texts.
/// </summary>
public sealed class ThemeCatalogTests
{
    /// <summary>
    /// The catalogue lists the themes in the order system, light, dark.
    /// </summary>
    [Fact]
    public void AllListsSystemLightDarkInOrder()
        => Assert.Equal([ThemeMode.System, ThemeMode.Light, ThemeMode.Dark], ThemeCatalog.All);

    /// <summary>
    /// Converting every listed theme to its setting string and parsing it back returns the same theme, and the system theme is stored as "system".
    /// </summary>
    [Fact]
    public void EveryThemeRoundTripsThroughItsSetting()
    {
        Assert.All(ThemeCatalog.All, static theme =>
        {
            Assert.True(ThemeCatalog.TryParse(ThemeCatalog.ToSetting(theme), out ThemeMode parsed));
            Assert.Equal(theme, parsed);
        });

        Assert.Equal("system", ThemeCatalog.ToSetting(ThemeMode.System));
    }

    /// <summary>
    /// Parsing rejects null and the wrong-case value "Dark" and yields the system theme as the output.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("Dark")]
    public void TryParseRejectsUnknownAndWrongCaseValues(string? setting)
    {
        Assert.False(ThemeCatalog.TryParse(setting, out ThemeMode parsed));
        Assert.Equal(ThemeMode.System, parsed);
    }

    /// <summary>
    /// The display text of every listed theme is different from that of every other theme.
    /// </summary>
    [Fact]
    public void GetDisplayTextIsDistinctForEveryTheme()
    {
        HashSet<OwnText> texts = [];

        Assert.All(ThemeCatalog.All, theme => Assert.True(texts.Add(ThemeCatalog.GetDisplayText(theme))));
        Assert.Equal(ThemeCatalog.All.Count, texts.Count);
    }
}
