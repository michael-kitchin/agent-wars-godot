using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the weather icons of the new-game preview.</summary>
/// <remarks>
/// <para>Purpose: Proves the preview shows the weather that the first turn of a match would have, follows the month, and shows nothing when the weather is off.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The maps.</param>
public sealed class PreviewWeatherTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Each hex shows the icon of its weather in the starting month, and a different month changes some.</summary>
    [Fact]
    public void EachHexShowsTheWeatherOfTheStartingMonth()
    {
        GameMap map = maps.Map("western_europe");
        LobbyOptions january = LobbyOptions.Default with { Weather = BonusLevel.Low, StartMonth = 1 };
        LobbyOptions july = january with { StartMonth = 7 };

        var inJanuary = PreviewWeather.Overlays(map, january);
        var inJuly = PreviewWeather.Overlays(map, july);

        Assert.Equal(map.Hexes.Count, inJanuary.Length);
        HexCell sample = inJanuary[0].Cell;
        TipIcon expected = WeatherRules.StateAt(map, sample, 1, 1) switch
        {
            WeatherState.Rain => TipIcon.WeatherRain,
            WeatherState.Snow => TipIcon.WeatherSnow,
            WeatherState.Heat => TipIcon.WeatherHeat,
            _ => TipIcon.WeatherMild,
        };
        Assert.Equal(expected, Assert.Single(inJanuary[0].Icons));
        Assert.NotEqual(inJanuary.Select(overlay => overlay.Icons[0]), inJuly.Select(overlay => overlay.Icons[0]));
    }

    /// <summary>With the weather off nothing is drawn.</summary>
    [Fact]
    public void NoWeatherShowsNoIcons() =>
        Assert.Empty(PreviewWeather.Overlays(maps.Map("western_europe"), LobbyOptions.Default with { Weather = BonusLevel.Off }));
}
