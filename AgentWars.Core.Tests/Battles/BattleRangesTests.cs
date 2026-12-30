using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the numbers of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's sub-unit count test and pins the movement and range tables.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleRangesTests
{
    /// <summary>The tables hold the reference's numbers.</summary>
    /// <remarks>
    /// <para>Purpose: Movement 2, 4, 3, 0, 0, ranged 2, 5, 10, 99, 0 and sub-units 8, 4, 4, 3, 1 in the order of the unit types.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Equal numbers, and the two reasons the reference words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTablesHoldTheReferencesNumbers()
    {
        UnitType[] types = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

        Assert.Equal([2, 4, 3, 0, 0], types.Select(BattleRanges.Movement));
        Assert.Equal([2, 5, 10, 99, 0], types.Select(BattleRanges.Ranged));
        Assert.Equal([8, 4, 4, 3, 1], types.Select(BattleRanges.SubUnitCount));
        Assert.Equal([true, true, true, true, false], types.Select(BattleRanges.HasRangedBaseline));
        Assert.Equal("Target out of range (infantry range 2)", BattleRanges.TargetOutOfRange(UnitType.Infantry, 2));
        Assert.Equal("Destination out of ferry range (4)", BattleRanges.FerryOutOfRange(BattleRanges.AirFerryRange));
    }

    /// <summary>An owner sum is the weight of that owner only.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's one sub-unit count case, with a seat and Neutral in place of its text owners.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8 for the seat's infantry and 0 for an owner with no unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOwnerSumIsTheWeightOfThatOwnerOnly()
    {
        Owner alpha = Owner.Of(new SeatId(1));
        Owner beta = Owner.Of(new SeatId(2));
        HexCell cell = HexCell.Parse("81263ffffffffff");
        UnitId Id(UnitType type, int ordinal) => new(new SideCode(SeatKind.Human, 1), type, ordinal);
        MatchUnit[] units =
        [
            new(Id(UnitType.Infantry, 1), alpha, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), 0),
            new(Id(UnitType.Armor, 1), beta, cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), 1),
        ];

        Assert.Equal(8, BattleRanges.SubUnitCountForOwner(PlainSettings.Off, units, alpha));
        Assert.Equal(4, BattleRanges.SubUnitCountForOwner(PlainSettings.Off, units, beta));
        Assert.Equal(0, BattleRanges.SubUnitCountForOwner(PlainSettings.Off, units, Owner.Neutral));
    }
}
