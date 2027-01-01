using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tests.Battles;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests where front lines run.</summary>
/// <remarks>
/// <para>Purpose: A front line must follow the units that a view shows, and show a viewer nothing more.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class FrontLinesTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public FrontLinesTests(MapFixture maps) => _maps = maps;

    private static HexCell Middle => BattleSamples.Hex;

    /// <summary>Front lines are on with nothing saved, and their launch option word switches them off.</summary>
    [Fact]
    public void FrontLinesAreOnByDefaultAndCanBeSwitchedOff()
    {
        Assert.True(EffectSet.IsOn(LookEffect.FrontLines, new HashSet<LookEffect>(), default));
        Assert.Equal([LookEffect.FrontLines], MapLaunchOptions.Parse(["effects-off=frontlines"]).EffectsOff);
    }

    /// <summary>Neighboring hexes of two sides, or of a side and Neutral, share a front line, and those of one side do not.</summary>
    [Theory]
    [InlineData(2, false, 1)]
    [InlineData(1, false, 0)]
    [InlineData(1, true, 1)]
    public void NeighborsWithAnotherOwnerFaceEachOther(int other, bool neutral, int expected)
    {
        HexCell next = Neighbor(Middle);
        BattleUnitView facing = Row(other, next, 2);
        if (neutral)
        {
            facing = facing with { Owner = Owner.Neutral };
        }

        var edges = FrontLines.Of(Board(Row(1, Middle, 1), facing));

        Assert.Equal(expected, edges.Length);
        if (expected == 1)
        {
            (HexCell origin, HexCell destination) = HexGrid.EdgeCells(edges[0]);
            Assert.Equal(new[] { Middle, next }.Order(), new[] { origin, destination }.Order());
        }
    }

    /// <summary>A pile that holds two sides faces a neighbor of either one.</summary>
    [Fact]
    public void AMixedPileFacesItsNeighbors() =>
        Assert.Single(FrontLines.Of(Board(Row(1, Middle, 1), Row(2, Middle, 2), Row(1, Neighbor(Middle), 3))));

    /// <summary>Opposing units two hexes apart, or in one hex, have no front line.</summary>
    [Fact]
    public void UnitsThatAreNotNeighborsHaveNone()
    {
        HexCell far = HexGrid.Disk(Middle, 2).Except(HexGrid.Disk(Middle, 1)).Order().First();

        Assert.Empty(FrontLines.Of(Board(Row(1, Middle, 1), Row(2, far, 2))));
        Assert.Empty(FrontLines.Of(Board(Row(1, Middle, 1), Row(2, Middle, 2))));
    }

    /// <summary>Each edge is listed once, from its lower hex, in a fixed order that the order of the units does not change.</summary>
    [Fact]
    public void EachEdgeIsListedOnceInAFixedOrder()
    {
        HexCell[] ring = [.. HexGrid.Disk(Middle, 1).Where(cell => cell != Middle).Order()];
        BattleUnitView[] rows = [Row(1, Middle, 1), .. ring.Select((cell, index) => Row(2, cell, index + 2))];

        var edges = FrontLines.Of(Board(rows));
        var turned = FrontLines.Of(Board([.. rows.Reverse()]));

        Assert.Equal(ring.Length, edges.Length);
        Assert.Equal(edges, turned);
        Assert.All(edges, edge => Assert.True(HexGrid.EdgeCells(edge).Origin < HexGrid.EdgeCells(edge).Destination));
        (HexCell Origin, HexCell Destination)[] cells = [.. edges.Select(HexGrid.EdgeCells)];
        Assert.Equal(cells.OrderBy(pair => pair.Origin).ThenBy(pair => pair.Destination), cells);
    }

    /// <summary>On the world map, an enemy that shows makes a front line, and a ghost or an enemy that the view leaves out makes none.</summary>
    [Fact]
    public void OnlyUnitsThatTheViewShowsCount()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, true, SeatKind.Human, SeatKind.Ai), 1);
        HexCell near = Neighbor(view.Own.Units[0].Cell);
        var enemy = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Armor, 7);
        SeenUnit shown = view.OtherUnits.Length > 0 ? view.OtherUnits[0] with { Cell = near } : new SeenUnit(enemy, Owner.Of(new SeatId(2)), near, 1);
        var ghost = new UnitIntel(enemy, Owner.Of(new SeatId(2)), near, false, 1, 9);
        MatchView alone = view with { OtherUnits = [], UnitSightings = [ghost], HexSightings = [], TurnNumber = 2 };

        MapBoard with = MapBoard.Create(map, view with { OtherUnits = [shown] }, new SeatId(1));
        MapBoard without = MapBoard.Create(map, alone, new SeatId(1));

        Assert.NotEmpty(FrontLines.Of(with));
        Assert.Single(without.LastSeen);
        Assert.Empty(FrontLines.Of(without));
    }

    /// <summary>A neighbor of a hex.</summary>
    private static HexCell Neighbor(HexCell cell) => HexGrid.Disk(cell, 1).Where(other => other != cell).Order().First();

    /// <summary>One unit of a side.</summary>
    private static BattleUnitView Row(int seat, HexCell cell, int ordinal) => BattleSamples.Row(BattleSamples.Sub(seat, UnitType.Infantry, ordinal, 1), cell);

    /// <summary>A battle board of some units, seen by an observer.</summary>
    private static BattleUnitBoard Board(params BattleUnitView[] units) =>
        BattleUnitBoard.Create(BattleSamples.View(1, units), null, new HashSet<SeatId>());
}
