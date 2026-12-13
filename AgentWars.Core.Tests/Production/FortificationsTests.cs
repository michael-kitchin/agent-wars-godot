using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Tests the fortified and fortifiable cells of a hex.</summary>
/// <remarks>
/// <para>Purpose: Checks that a cell can be fortified when it is urban, not rubble and not fortified, as the reference counts it.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The list equals the urban cells of the hex, less the fortified ones and the rubble ones.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationsTests
{
    /// <summary>Starts a match on a small regional map.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each test a map and a state.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A map, a new match and a hex with at least four urban cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, MatchState State, HexCell Hex) Start()
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "caribbean");
        var request = new NewMatchRequest(new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), false), [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        HexCell hex = map.Hexes.Values.First(candidate => candidate.Infrastructure.UrbanCells >= 4).Cell;
        return (map, MatchSetup.Create(map, request, new SeededRandomSources()), hex);
    }

    /// <summary>A hex with no fortifications and no rubble can fortify every urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: The list must equal the map's urban count, in cell order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: As many cells as the hex has urban cells, sorted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllUrbanCellsCanBeFortifiedAtFirst()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        ImmutableArray<HexCell> cells = Fortifications.FortifiableCells(map, state, hex);
        Assert.Equal(map.Hexes[hex].Infrastructure.UrbanCells, cells.Length);
        Assert.Equal(cells.Order(), cells);
        Assert.Equal(0, Fortifications.FortifiedCount(state, hex));
    }

    /// <summary>A fortified cell leaves the list and is counted.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the fortified count and that a fortified cell cannot be fortified again.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One cell fewer in the list and a count of 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCellLeavesTheList()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        HexCell cell = Fortifications.FortifiableCells(map, state, hex)[0];
        MatchState fortified = state with { FortifiedCells = state.FortifiedCells.Add(hex, [cell]) };
        ImmutableArray<HexCell> cells = Fortifications.FortifiableCells(map, fortified, hex);
        Assert.DoesNotContain(cell, cells);
        Assert.Equal(map.Hexes[hex].Infrastructure.UrbanCells - 1, cells.Length);
        Assert.Equal(1, Fortifications.FortifiedCount(fortified, hex));
    }

    /// <summary>A hex with rubble counts its fortifiable cells after the rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts a cell as fortifiable only when it is urban, not rubble and not fortified, so a rubble cell leaves the list even though the map still calls it urban.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The rubble cell is not in the list, and the list is one cell shorter than the map's urban count, with one more cell fortified and one fewer after both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RubbleCellsCannotBeFortified()
    {
        (GameMap map, MatchState state, HexCell hex) = Start();
        ImmutableArray<HexCell> all = Fortifications.FortifiableCells(map, state, hex);
        ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble = ImmutableSortedDictionary<HexCell, TacticalFeatures>.Empty.Add(all[0], new TacticalFeatures(true, false, false));
        ImmutableArray<HexCell> afterRubble = Fortifications.FortifiableCells(map, state with { Rubble = rubble }, hex);
        Assert.DoesNotContain(all[0], afterRubble);
        Assert.Equal(all.Length - 1, afterRubble.Length);

        MatchState fortified = state with { FortifiedCells = state.FortifiedCells.Add(hex, [all[1]]) };
        Assert.Equal(all.Length - 2, Fortifications.FortifiableCells(map, fortified with { Rubble = rubble }, hex).Length);
    }
}
