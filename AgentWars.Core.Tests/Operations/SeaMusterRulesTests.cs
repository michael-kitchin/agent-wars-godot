using System.Collections.Immutable;
using AgentWars.Core.Operations;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests when a sea muster is ready to sail, ported from the reference's muster rule tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the waiting, the timeout and the campaign lift rules.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeaMusterRulesTests
{
    /// <summary>Lists infantry unit types.</summary>
    /// <remarks>
    /// <para>Purpose: The muster rule reads the types of the troops that are present.</para>
    /// <para>When to use: Called by <see cref="Ready"/> and the cases.</para>
    /// <para>Expected outcome: The infantry type repeated count times.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many troops.</param>
    private static ImmutableArray<UnitType> Infantry(int count) => [.. Enumerable.Repeat(UnitType.Infantry, count)];

    /// <summary>Asks the muster rule with a ready default.</summary>
    /// <remarks>
    /// <para>Purpose: Cases change only the values that matter to them.</para>
    /// <para>When to use: Called by every case.</para>
    /// <para>Expected outcome: The answer of the rule, with two infantry present, two troops and one ship remaining and a minimum of two unless changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="present">The troop types at the port, or two infantry.</param>
    /// <param name="remainingUnits">The troops left in the operation.</param>
    /// <param name="shipsPresent">The ships at the port.</param>
    /// <param name="remainingShips">The ships left in the operation.</param>
    /// <param name="timedOut">Whether the muster timed out.</param>
    /// <param name="min">The least troops to sail with at the timeout.</param>
    /// <param name="lift">Whether it is a campaign lift.</param>
    private static bool Ready(ImmutableArray<UnitType>? present = null, int remainingUnits = 2, int shipsPresent = 1, int remainingShips = 1, bool timedOut = false, int min = 2, bool lift = false) =>
        SeaMusterRules.Ready(present ?? Infantry(2), remainingUnits, shipsPresent, remainingShips, timedOut, min, lift);

    /// <summary>No ship at the port is never ready.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False with and without the timeout.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void NoShipAtThePortIsNeverReady()
    {
        Assert.False(Ready(shipsPresent: 0));
        Assert.False(Ready(shipsPresent: 0, timedOut: true));
    }

    /// <summary>A muster waits while a needed ship is still away.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for six troops with one of three ships.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWaitsWhileANeededShipIsStillAway() => Assert.False(Ready(Infantry(6), 6, 1, 3));

    /// <summary>A muster is ready once every troop and every needed ship is at the port.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterIsReadyOnceEveryTroopAndEveryNeededShipIsAtThePort() => Assert.True(Ready(Infantry(6), 6, 3, 3));

    /// <summary>A muster waits only for the ships that remain.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for four armor units and two ships.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWaitsOnlyForTheShipsThatRemain() => Assert.True(Ready([.. Enumerable.Repeat(UnitType.Armor, 4)], 4, 2, 2));

    /// <summary>A muster waits for a troop that has not arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AMusterWaitsForATroopThatHasNotArrived() => Assert.False(Ready(remainingUnits: 3));

    /// <summary>A timed-out muster sails with every troop present.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutMusterSailsWithEveryTroopPresent() => Assert.True(Ready(remainingShips: 3, timedOut: true));

    /// <summary>A timed-out muster below the minimum is not ready.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False in both cases.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutMusterBelowTheMinimumIsNotReady()
    {
        Assert.False(Ready(Infantry(1), 4, remainingShips: 2, timedOut: true));
        Assert.False(Ready(Infantry(3), 6, timedOut: true, min: 4));
    }

    /// <summary>A timed-out campaign lift counts only the troops its present ships can carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed answers.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutCampaignLiftCountsOnlyTheTroopsItsPresentShipsCanCarry()
    {
        Assert.False(Ready(Infantry(6), 6, 1, 3, true, 6, true));
        Assert.False(Ready(Infantry(6), 6, 1, 3, true, 6, false));
        Assert.True(Ready(Infantry(6), 6, 2, 3, true, 6, false));
        Assert.True(Ready(Infantry(6), 6, 3, 3, true, 6, true));
    }

    /// <summary>A timed-out raid sails when its ships carry three quarters of its troops.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False with one ship and true with two.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutRaidSailsWhenItsShipsCarryThreeQuartersOfItsTroops()
    {
        Assert.False(Ready(Infantry(6), 8, 1, 2, true, 2));
        Assert.True(Ready(Infantry(6), 8, 2, 2, true, 2));
    }

    /// <summary>A timed-out raid needs at least the minimum.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for two troops with one ship.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutRaidNeedsAtLeastTheMinimum() => Assert.True(Ready(Infantry(2), 2, 1, timedOut: true));

    /// <summary>A timed-out raid counts only what its ships can carry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False for six troops with one of two ships.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutRaidCountsOnlyWhatItsShipsCanCarry() => Assert.False(Ready(Infantry(6), 6, 1, 2, true));

    /// <summary>A timed-out campaign lift keeps its own minimum.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the same name in the reference's tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True for four troops with its minimum of four.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ATimedOutCampaignLiftKeepsItsOwnMinimum() => Assert.True(Ready(Infantry(4), 8, 1, 2, true, 4, true));
}
