using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Small battle views and sub-units for the battle tests.</summary>
/// <remarks>
/// <para>Purpose: Builds the same two-sided scene for every test without a match.</para>
/// <para>When to use: By the tests of the battle types.</para>
/// <para>Expected outcome: A view of two sides on cells of one hex's neighborhood.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleSamples
{
    public static readonly Owner Lead = Owner.Of(new SeatId(1));

    public static readonly Owner Opposing = Owner.Of(new SeatId(2));

    public static readonly HexCell Hex = HexCell.Parse("831f9dfffffffff");

    public static ImmutableArray<HexCell> Cells { get; } = [Hex, .. HexGrid.Disk(Hex, 2).Where(cell => cell != Hex).Take(7)];

    public static UnitId Parent(int seat, UnitType type, int ordinal) => new(new SideCode(seat == 1 ? SeatKind.Human : SeatKind.Ai, seat), type, ordinal);

    public static SubUnitId Sub(int seat, UnitType type, int ordinal, int slot) => new(Parent(seat, type, ordinal), slot);

    public static SubUnit Unit(SubUnitId id, HexCell cell) => new(id, Owner.Of(new SeatId(id.Parent.Side.Number)), id.Parent.Type, cell);

    public static BattleUnitView Row(SubUnitId id, HexCell cell, string? carrier = null) =>
        new(id.ToString(), Owner.Of(new SeatId(id.Parent.Side.Number)), id.Parent.Type, cell) { EmbarkedOn = carrier };

    public static BattleView View(int beat, params BattleUnitView[] units) =>
        new("tb-1", Hex, 1, beat, Lead, Opposing, BattleShape.TwoParty, [.. Cells.Select(cell => new BattleCellView(cell, "A1", TerrainKind.Plains, true, [], []))], [.. units]);

    public static DieRoll Die(HexCell cell) =>
        new() { Kind = DieRollKind.Melee, Owner = Lead, Unit = UnitType.Infantry, Defense = null, Threshold = 4, Face = 3, Cell = cell };

    /// <summary>Makes a flat surface about the sample battle whose texels are one world unit, so that cells are about ten apart.</summary>
    /// <returns>The frame.</returns>
    public static SurfaceFrame LocalFrame()
    {
        const double Texel = 0.002;
        var projection = new MillerProjection();
        PlanePoint center = projection.Project(HexGrid.Center(BattleSamples.Hex));
        return new SurfaceFrame
        {
            Projection = projection,
            West = center.X - (128 * Texel),
            North = center.Y + (128 * Texel),
            TexelSize = Texel,
            Columns = 256,
            Rows = 256,
            UnitsPerPlane = 1.0 / Texel,
            UnitsPerMeter = 0.5,
            Wraps = false,
        };
    }

    /// <summary>Makes flat land on the local frame.</summary>
    public static MapSurface LocalSurface() => GroundFactory.Surface(LocalFrame(), (_, _) => 0.0);
}
