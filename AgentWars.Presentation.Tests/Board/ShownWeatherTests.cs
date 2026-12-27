using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Tests.Battles;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests which weather the map shows.</summary>
/// <remarks>
/// <para>Purpose: The weather rule, unexplored hexes and a battle's own turn.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class ShownWeatherTests(MapFixture maps)
{
    /// <summary>With the rule off every cell is mild, and with it on every hex shows the rules' weather, seen or not.</summary>
    /// <remarks>
    /// <para>Purpose: The effects follow the weather bonus and ignore fog.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: All mild off, and the state of the view's turn on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEffectsFollowTheRuleOnEveryHex()
    {
        GameMap map = maps.Map("western_europe");
        MatchView world = World(map, BonusLevel.Low);
        ImmutableArray<HexCell> cells = [.. map.Hexes.Keys.Order()];

        ImmutableArray<WeatherState> on = ShownWeather.ForCells(map, world, cells);
        ImmutableArray<WeatherState> off = ShownWeather.ForCells(map, World(map, BonusLevel.Off), cells);

        Assert.Equal(cells.Select(cell => WeatherRules.StateAt(map, cell, world.TurnNumber, world.Settings.Bonuses.StartMonth)), on);
        Assert.Contains(on, state => state != WeatherState.Mild);
        Assert.All(off, state => Assert.Equal(WeatherState.Mild, state));
    }

    /// <summary>A battle shows the weather of the turn it began in.</summary>
    /// <remarks>
    /// <para>Purpose: The engine fixes a battle's weather at its start.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The state of the battle's turn, although the world view is turns later.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleShowsTheWeatherOfItsOwnTurn()
    {
        GameMap map = maps.Map("western_europe");
        MatchView world = World(map, BonusLevel.Low);
        int month = world.Settings.Bonuses.StartMonth;
        (HexCell hex, int later) = map.Hexes.Keys.Order()
            .SelectMany(cell => Enumerable.Range(2, 12).Select(turn => (cell, turn)))
            .First(pair => WeatherRules.StateAt(map, pair.cell, 1, month) != WeatherRules.StateAt(map, pair.cell, pair.turn, month));
        BattleView battle = BattleSamples.View(1) with { Hex = hex };

        WeatherState shown = ShownWeather.ForBattle(map, world with { TurnNumber = later }, battle);

        Assert.Equal(WeatherRules.StateAt(map, hex, battle.StrategicTurn, month), shown);
    }

    /// <summary>Makes a world view with a weather bonus.</summary>
    /// <param name="map">The map.</param>
    /// <param name="weather">The weather bonus.</param>
    private static MatchView World(GameMap map, BonusLevel weather)
    {
        MatchView world = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai), 1);
        return world with { Settings = world.Settings with { Bonuses = world.Settings.Bonuses with { Weather = weather } } };
    }
}
