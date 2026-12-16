using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Battles.Movement;

/// <summary>Tests which cells a mover may enter when another side fortified them.</summary>
/// <remarks>
/// <para>Purpose: Ports the 3 cases of the reference's <c>tacticalFortificationMovement.test.ts</c>.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchSetTests
{
    /// <summary>The first side of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's human seat.</para>
    /// <para>When to use: As the owner of a fortification.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner First = Owner.Of(new SeatId(1));

    /// <summary>The second side of the cases.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first AI seat.</para>
    /// <para>When to use: As the mover that is not the owner.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Owner Second = Owner.Of(new SeatId(2));

    /// <summary>Builds a battle with fortifications.</summary>
    /// <remarks>
    /// <para>Purpose: Only the owners matter to these cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A battle with the given owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owners">The fortified cells and their owners.</param>
    private static Battle Fortified(params (HexCell Cell, Owner Owner)[] owners) =>
        BattleFixtures.Bare() with { FortificationOwners = owners.ToImmutableSortedDictionary(pair => pair.Cell, pair => pair.Owner) };

    /// <summary>The owner is not blocked and another side is.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Not blocked for the owner, blocked for the other, not blocked on an open cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOwnerIsNotBlockedAndAnotherSideIs()
    {
        HexCell fort = BattleHexFixtures.Cell(10, 10);
        HexCell open = BattleHexFixtures.Cell(10, 11);
        Battle battle = Fortified((fort, First));

        Assert.False(MarchSet.BlockedByFortification(battle, fort, First));
        Assert.True(MarchSet.BlockedByFortification(battle, fort, Second));
        Assert.False(MarchSet.BlockedByFortification(battle, open, Second));
    }

    /// <summary>The march set keeps the origin and drops another side's fortification.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's second case. The origin goes last when it was dropped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The owner sees all three cells. The other side keeps the fortification it stands on and the open cell, and not the origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMarchSetKeepsTheOriginAndDropsAnotherSidesFortification()
    {
        HexCell origin = BattleHexFixtures.Cell(10, 12);
        HexCell fort = BattleHexFixtures.Cell(10, 13);
        HexCell open = BattleHexFixtures.Cell(10, 14);
        Battle battle = Fortified((fort, First), (origin, First));
        HexCell[] footprint = [origin, fort, open];

        MarchSet owner = MarchSet.ForMover(battle, footprint, First, origin);
        MarchSet attacker = MarchSet.ForMover(battle, footprint, Second, fort);

        Assert.Equal(footprint, owner.Cells);
        Assert.Equal([open, fort], attacker.Cells);
        Assert.False(attacker.Contains(origin));
    }

    /// <summary>No owner record is the full footprint.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every footprint cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOwnerRecordIsTheFullFootprint()
    {
        HexCell[] footprint = [BattleHexFixtures.Cell(10, 15), BattleHexFixtures.Cell(10, 16), BattleHexFixtures.Cell(10, 17)];

        MarchSet set = MarchSet.ForMover(Fortified(), footprint, Second, null);

        Assert.Equal(footprint, set.Cells);
    }
}
