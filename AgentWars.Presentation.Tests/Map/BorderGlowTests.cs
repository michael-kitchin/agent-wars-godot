using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests which edges of each hex glow with its side's color.</summary>
/// <remarks>
/// <para>Purpose: The glow outlines a territory and must tell nothing that the known controllers do not.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BorderGlowTests
{
    private static readonly Owner First = Owner.Of(new SeatId(1));

    private static readonly Owner Second = Owner.Of(new SeatId(2));

    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public BorderGlowTests(MapFixture maps) => _maps = maps;

    /// <summary>The border glow is on with nothing saved, and its launch option word switches it off.</summary>
    [Fact]
    public void TheGlowIsOnByDefaultAndCanBeSwitchedOff()
    {
        Assert.True(EffectSet.IsOn(LookEffect.Glow, new HashSet<LookEffect>(), default));
        Assert.Equal([LookEffect.Glow], MapLaunchOptions.Parse(["effects-off=glow"]).EffectsOff);
    }

    /// <summary>A side's two hexes do not glow between them, and each still glows toward everything else.</summary>
    [Fact]
    public void ASidesOwnHexesDoNotGlowBetweenThem()
    {
        (CellEdgeTable table, int number, int across) = TwoNeighbors();
        byte[] masks = Masks(table, new() { [number] = First, [across] = First });

        Assert.False(Glows(table, masks, number, across));
        Assert.False(Glows(table, masks, across, number));
        Assert.Equal(table.EdgeCount(number) - 1, int.PopCount(masks[number]));
        Assert.Equal(table.Cells.Length + 1, masks.Length);
        Assert.Equal(0, masks[0]);
    }

    /// <summary>Two sides each glow on their own side of the line between them.</summary>
    [Fact]
    public void TwoSidesEachGlowOnTheirOwnSide()
    {
        (CellEdgeTable table, int number, int across) = TwoNeighbors();
        byte[] masks = Masks(table, new() { [number] = First, [across] = Second });

        Assert.True(Glows(table, masks, number, across));
        Assert.True(Glows(table, masks, across, number));
    }

    /// <summary>An unclaimed or unknown hex and a Neutral one count as different, and Neutral itself does not glow.</summary>
    [Fact]
    public void UnclaimedAndNeutralNeighborsCountAsDifferentAndNeutralDoesNotGlow()
    {
        (CellEdgeTable table, int number, int across) = TwoNeighbors();

        byte[] alone = Masks(table, new() { [number] = First });
        Assert.Equal((1 << table.EdgeCount(number)) - 1, alone[number]);
        Assert.Equal(0, alone[across]);

        byte[] neutral = Masks(table, new() { [number] = First, [across] = Owner.Neutral });
        Assert.True(Glows(table, neutral, number, across));
        Assert.Equal(0, neutral[across]);
    }

    /// <summary>The missing sixth edge of a pentagon never glows, and the edge of the map does.</summary>
    [Fact]
    public void APentagonsMissingEdgeNeverGlows()
    {
        MapSurface surface = _maps.MillerSurface("global");
        HexCell pentagon = HexGrid.Pentagons(surface.Cells[0].Resolution)[0];
        CellEdgeTable table = CellEdgeTable.Build(surface.Frame, [pentagon]);

        Assert.Equal(0b0001_1111, BorderGlow.Masks(table, _ => First)[1]);
    }

    private static byte[] Masks(CellEdgeTable table, Dictionary<int, Owner> owners)
    {
        Dictionary<HexCell, Owner> byCell = owners.ToDictionary(pair => table.Cells[pair.Key - 1], pair => pair.Value);
        return BorderGlow.Masks(table, cell => byCell.TryGetValue(cell, out Owner owner) ? owner : null);
    }

    private static bool Glows(CellEdgeTable table, byte[] masks, int number, int across)
    {
        int edge = Enumerable.Range(0, table.EdgeCount(number)).Single(index => table.Edge(number, index).Neighbor == across);
        return (masks[number] & (1 << edge)) != 0;
    }

    /// <summary>A hex with all its neighbors on the map, and one of them.</summary>
    private (CellEdgeTable Table, int Number, int Across) TwoNeighbors()
    {
        MapSurface surface = _maps.MillerSurface("western_europe");
        CellEdgeTable table = CellEdgeTable.Build(surface.Frame, surface.Cells);
        int number = Enumerable.Range(1, surface.Cells.Length)
            .First(candidate => Enumerable.Range(0, table.EdgeCount(candidate)).All(edge => table.Edge(candidate, edge).Neighbor > 0));
        return (table, number, table.Edge(number, 0).Neighbor);
    }
}
