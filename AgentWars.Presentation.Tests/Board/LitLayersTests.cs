using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests which layers of a piece a selection lights.</summary>
/// <remarks>
/// <para>Purpose: A layer must stand for the same unit as the callout's row, from the top down.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LitLayersTests
{
    /// <summary>The hex of every unit.</summary>
    private static readonly HexCell Cell = HexCell.Parse("831f25fffffffff");

    /// <summary>A unit of a seat.</summary>
    private static BoardUnit Unit(int seat, UnitType type, int ordinal)
    {
        var id = new UnitId(new SideCode(SeatKind.Ai, seat), type, ordinal);
        return new BoardUnit(id, Owner.Of(new SeatId(seat)), Cell, ordinal);
    }

    /// <summary>The first row is the top layer, whatever order the pile holds its units in.</summary>
    [Fact]
    public void TheFirstRowOfTheCalloutIsTheTopLayer()
    {
        BoardUnit second = Unit(2, UnitType.Armor, 1);
        BoardUnit naval = Unit(1, UnitType.Naval, 1);
        BoardUnit armor = Unit(1, UnitType.Armor, 1);
        ImmutableArray<BoardUnit> units = [second, naval, armor];

        Assert.Equal([armor, naval, second], CalloutOrder.Of(units));
        Assert.Equal(0b100, LitLayers.Of(units, id => id == armor.Id));
        Assert.Equal(0b010, LitLayers.Of(units, id => id == naval.Id));
        Assert.Equal(0b001, LitLayers.Of(units, id => id == second.Id));
        Assert.Equal(0b101, LitLayers.Of(units, id => id != naval.Id));
    }

    /// <summary>A unit past the last layer lights the bottom one, and no selection lights none.</summary>
    [Fact]
    public void UnitsPastTheTwentiethLightTheBottomLayer()
    {
        ImmutableArray<BoardUnit> units = [.. Enumerable.Range(1, 25).Select(ordinal => Unit(1, UnitType.Infantry, ordinal))];
        ImmutableArray<BoardUnit> rows = CalloutOrder.Of(units);

        Assert.Equal(1 << (PieceGeometry.MaxLayers - 1), LitLayers.Of(units, id => id == rows[0].Id));
        Assert.Equal(1, LitLayers.Of(units, id => id == rows[PieceGeometry.MaxLayers - 1].Id));
        Assert.Equal(1, LitLayers.Of(units, id => id == rows[24].Id));
        Assert.Equal(0, LitLayers.Of(units, _ => false));
        Assert.Equal(0, LitLayers.Of(default, _ => true));
    }

    /// <summary>The band stays on the straight side of its layer, just outside the rim.</summary>
    [Fact]
    public void TheBandLiesOnTheRimOfOneLayer()
    {
        PieceMeshData band = PieceMesh.Band();

        Assert.All(band.Positions, point =>
        {
            Assert.InRange(point.Y, 0.03 * PieceGeometry.Radius, PieceGeometry.LayerThickness - PieceGeometry.Chamfer);
            Assert.InRange(Math.Sqrt((point.X * point.X) + (point.Z * point.Z)), PieceGeometry.Radius, PieceGeometry.Radius * 1.02);
        });
    }
}
