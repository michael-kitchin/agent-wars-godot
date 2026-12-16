using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>Tests of the boarding phase of a battle and of its write to the roster.</summary>
/// <remarks>
/// <para>Purpose: Covers <c>applyTacticalEmbarkPhaseOnBattle</c> and <c>applyTacticalEmbarkCommittedOrdersToStrategicDb</c>.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BoardingTests
{
    /// <summary>Builds the order that puts the first infantry aboard the ship.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the order between the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BeatEmbark Order(UnitId land, UnitId carrier) => new(new SubUnitId(land, 1), new SubUnitId(carrier, 1));

    /// <summary>Boards a unit of the side and leaves a unit of another side alone.</summary>
    /// <remarks>
    /// <para>Purpose: The phase writes only the links of the side's own units.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The own unit is aboard, the other is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheSidesOwnUnitsBoard()
    {
        (BattleContext context, Owner side, _) = SlotEditsTests.Scene();
        Owner other = context.State.Units.First(unit => unit.Owner != side).Owner;
        Battle foreign = context.Battle with
        {
            SubUnits = [.. context.Battle.SubUnits.Select(unit => unit.Parent == SlotEditsTests.SecondInfantry ? unit with { Owner = other } : unit)],
        };

        Battle result = BoardingPhase.Apply(foreign, [Order(SlotEditsTests.FirstInfantry, SlotEditsTests.ShipParent), Order(SlotEditsTests.SecondInfantry, SlotEditsTests.ShipParent)], side);

        Assert.Equal(new SubUnitId(SlotEditsTests.ShipParent, 1), result.SubUnits.First(unit => unit.Parent == SlotEditsTests.FirstInfantry).EmbarkedOn);
        Assert.Null(result.SubUnits.First(unit => unit.Parent == SlotEditsTests.SecondInfantry).EmbarkedOn);
    }

    /// <summary>Returns the same battle for no orders.</summary>
    /// <remarks>
    /// <para>Purpose: A phase with no order changes nothing.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The same battle object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOrdersLeaveTheBattleAsItIs()
    {
        (BattleContext context, Owner side, _) = SlotEditsTests.Scene();

        Assert.Same(context.Battle, BoardingPhase.Apply(context.Battle, [], side));
    }

    /// <summary>Writes the link of infantry on a ship and of infantry on an air unit, and skips armor on an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The roster follows the carrier rules of the reference.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The first two parents carry a link and the tank does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRosterTakesOnlyLinksTheRulesAllow()
    {
        (BattleContext context, Owner side, _) = SlotEditsTests.Scene();
        BeatEmbark[] orders =
        [
            Order(SlotEditsTests.FirstInfantry, SlotEditsTests.ShipParent),
            Order(SlotEditsTests.SecondInfantry, SlotEditsTests.AirParent),
            Order(SlotEditsTests.TankParent, SlotEditsTests.AirParent),
        ];

        MatchState result = BoardingPersistence.Apply(context.State, context.Battle, side, orders);

        Assert.Equal(SlotEditsTests.ShipParent, result.Units.First(unit => unit.Id == SlotEditsTests.FirstInfantry).Carrier);
        Assert.Equal(SlotEditsTests.AirParent, result.Units.First(unit => unit.Id == SlotEditsTests.SecondInfantry).Carrier);
        Assert.Null(result.Units.First(unit => unit.Id == SlotEditsTests.TankParent).Carrier);
    }

    /// <summary>Clears the old links of a stack before it writes the new pairs.</summary>
    /// <remarks>
    /// <para>Purpose: A slot edit rewrites the whole stack.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The old link is gone and the new one is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SyncReplacesTheLinksOfTheStack()
    {
        (BattleContext context, Owner side, var cell) = SlotEditsTests.Scene();
        MatchState linked = BoardingPersistence.Apply(context.State, context.Battle, side, [Order(SlotEditsTests.FirstInfantry, SlotEditsTests.ShipParent)]);

        MatchState result = BoardingPersistence.Sync(linked, context.Battle, (side, cell), [Order(SlotEditsTests.SecondInfantry, SlotEditsTests.ShipParent)]);

        Assert.Null(result.Units.First(unit => unit.Id == SlotEditsTests.FirstInfantry).Carrier);
        Assert.Equal(SlotEditsTests.ShipParent, result.Units.First(unit => unit.Id == SlotEditsTests.SecondInfantry).Carrier);
    }
}
