using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the sample weather of the map proof.</summary>
/// <remarks>
/// <para>Purpose: The words of the option and the mixed pattern.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProofWeatherTests
{
    /// <summary>The hex that the mixed sample is laid around.</summary>
    private static readonly HexCell Look = HexCell.Parse("831f9dfffffffff");

    /// <summary>The mixed sample holds every state around the look, mild on the look's own hex, the same each time.</summary>
    /// <remarks>
    /// <para>Purpose: One picture shows every effect beside mild hexes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Four states, a mild look and equal results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMixedSampleHoldsEveryState()
    {
        ImmutableArray<HexCell> cells = [.. HexGrid.Disk(Look, 8).Order()];

        ImmutableArray<WeatherState> first = ProofWeatherField.For(cells, Look, ProofWeather.Mixed);

        Assert.Equal(Enum.GetValues<WeatherState>().Order(), first.Distinct().Order());
        Assert.Equal(WeatherState.Mild, first[cells.IndexOf(Look)]);
        Assert.Equal(first, ProofWeatherField.For(cells, Look, ProofWeather.Mixed));
        Assert.Equal(first.Length, ProofWeatherField.For(cells, null, ProofWeather.Mixed).Length);
    }

    /// <summary>A single weather covers every cell, and a battle's mixed sample rains.</summary>
    /// <remarks>
    /// <para>Purpose: The other three words and the battle proof.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One state everywhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASingleSampleCoversEveryCell()
    {
        ImmutableArray<HexCell> cells = [.. HexGrid.Disk(Look, 2)];

        Assert.All(ProofWeatherField.For(cells, null, ProofWeather.Snow), state => Assert.Equal(WeatherState.Snow, state));
        Assert.Equal(WeatherState.Rain, ProofWeatherField.ForBattle(ProofWeather.Mixed));
    }

    /// <summary>The launch option reads the four words, refuses others and clashes with a match.</summary>
    /// <remarks>
    /// <para>Purpose: The <c>weather=</c> option.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A proof option, a problem for a bad word and one with <c>match=</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLaunchOptionIsAProofOption()
    {
        foreach ((string word, ProofWeather expected) in new[] { ("rain", ProofWeather.Rain), ("snow", ProofWeather.Snow), ("heat", ProofWeather.Heat), ("mixed", ProofWeather.Mixed) })
        {
            MapLaunchOptions options = MapLaunchOptions.Parse([$"weather={word}"]);
            Assert.Equal((expected, true), (options.Weather, options.ProofRequested));
            Assert.Empty(options.Problems);
        }

        MapLaunchOptions bad = MapLaunchOptions.Parse(["weather=hail"]);
        Assert.Null(bad.Weather);
        Assert.Equal("Bad option 'weather=hail'. The default is used.", Assert.Single(bad.Problems));
        MapLaunchOptions match = MapLaunchOptions.Parse(["match=western_europe", "weather=rain"]);
        Assert.Null(match.Weather);
        Assert.Contains("weather", Assert.Single(match.Problems), StringComparison.Ordinal);
    }
}
