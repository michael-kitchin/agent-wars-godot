using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Checks which plumes rise over rubble.</summary>
[Collection(LoadedMapsGroup.Name)]
public sealed class SmokeLookTests(MapFixture maps)
{
    /// <summary>Smoke rises from a hex that lost cities, from its heaps or from its lost cells when no heap is drawn, and from no other hex.</summary>
    /// <remarks>
    /// <para>Purpose: Every rubble hex smokes, with or without the urban blocks.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No plume without damage, and plumes with and without spots after a city is lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARubbleHexSmokes()
    {
        GameMap map = maps.Map("western_europe");
        MapSurface surface = maps.MillerSurface("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, surface);
        StrategicHex city = map.Hexes.Values.OrderByDescending(hex => hex.Infrastructure.UrbanCells).ThenBy(hex => hex.Cell).First();
        MapBoard whole = BoardOf(map);
        MapBoard damaged = BoardOf(map, new HexDamage(city.Cell, city.Infrastructure with { UrbanCells = city.Infrastructure.UrbanCells / 2 }));

        Assert.Empty(SmokeSources.ForBoard(whole, spots, surface));
        Assert.Equal(SmokeLook.PlumesPerHex, SmokeSources.ForBoard(damaged, spots, surface).Length);
        Assert.Equal(SmokeLook.PlumesPerHex, SmokeSources.ForBoard(damaged, null, surface).Length);
    }

    private static MapBoard BoardOf(GameMap map, params HexDamage[] damage)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Damage = [.. damage] }, new SeatId(1));
    }

    private static IEnumerable<SmokeSource> Sources(string hex, int count) =>
        Enumerable.Range(0, count).Select(index => new SmokeSource(hex, index, index, -index, 0.1));

    /// <summary>A hex has at most its share of plumes, and they are the same whatever other hexes hold.</summary>
    /// <remarks>
    /// <para>Purpose: Each hex's smoke looks the same whenever it is drawn.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The plumes of a hex are unchanged when another hex has rubble.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexKeepsItsPlumes()
    {
        SmokePlume[] alone = [.. SmokeLook.Choose(Sources("a", 20), 3, 100)];
        SmokePlume[] both = [.. SmokeLook.Choose(Sources("a", 20).Concat(Sources("b", 20)), 3, 100)];

        Assert.Equal(3, alone.Length);
        Assert.Equal(6, both.Length);
        Assert.All(alone, plume => Assert.Equal(1.0, plume.Growth));
        Assert.Equal(alone, SmokeLook.Choose(Sources("a", 20), _ => 3, 100));
        Assert.Equal(4, SmokeLook.Choose(Sources("a", 20).Concat(Sources("b", 20)), hex => hex == "a" ? 3 : 1, 100).Count());
        Assert.All(alone, plume => Assert.Contains(plume, both));
        Assert.All(both, plume =>
        {
            Assert.InRange(plume.Period, SmokeLook.PeriodMin, SmokeLook.PeriodMax);
            Assert.InRange(plume.Phase, 0.0, 1.0);
        });
    }

    /// <summary>Smoke shows in full at the close view, fades as the view widens and is gone from sixteen hexes across, and a battle's larger plumes show from farther out.</summary>
    /// <remarks>
    /// <para>Purpose: Plumes show over a strategic view of a city, not only at the closest views, and do not pop.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Full at the close view and at 12 hexes, half at 14 and none from 16, and each 1.8 times wider in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SmokeShowsFromTheCloseView()
    {
        double close = WeatherZoom.HexesAcross(CameraPose.CloseDistance, 16.0 / 9.0);
        Assert.Equal(1.0, SmokeLook.Strength(close, 1.0));
        Assert.Equal(1.0, SmokeLook.Strength(SmokeLook.FullHexes, 1.0));
        Assert.Equal(0.5, SmokeLook.Strength(14.0, 1.0), 9);
        Assert.Equal(0.0, SmokeLook.Strength(SmokeLook.GoneHexes, 1.0));
        Assert.Equal(0.0, SmokeLook.Strength(40.0, 1.0));
        Assert.Equal(1.0, SmokeLook.Strength(SmokeLook.FullHexes * SmokeLook.BattleScale, SmokeLook.BattleScale), 9);
        Assert.Equal(0.5, SmokeLook.Strength(14.0 * SmokeLook.BattleScale, SmokeLook.BattleScale), 9);
        Assert.Equal(0.0, SmokeLook.Strength(SmokeLook.GoneHexes * SmokeLook.BattleScale, SmokeLook.BattleScale), 9);
    }

    /// <summary>The map's cap takes every hex's first plume before any hex's second.</summary>
    /// <remarks>
    /// <para>Purpose: Every rubble hex smokes while there is room.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Ten hexes and a cap of ten give one plume each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCapSharesPlumesAcrossHexes()
    {
        SmokePlume[] plumes = [.. SmokeLook.Choose(Enumerable.Range(0, 10).SelectMany(hex => Sources($"h{hex}", 8).Select(source => source with { Top = hex })), 3, 10)];

        Assert.Equal(10, plumes.Length);
        Assert.Equal(10, plumes.Select(plume => plume.Base).Distinct().Count());
    }
}
