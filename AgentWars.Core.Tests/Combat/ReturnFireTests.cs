using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks which defenders can fire back at an attacker's hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the strategic cases of the reference's return fire eligibility tests. The tactical cases and the cases of a missing airport callback belong to the tactical battle, and here the airport is read from the state.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Ground units fire back within their weapon range, and an air unit needs an intact airport and a hex within strike range.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReturnFireTests
{
    /// <summary>Builds a ledger with a defender of seat 2 on the fixture's base hex and finds an attacker hex at a distance.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the setup of each case.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The ledger, the defender and a hex whose distance from the defender is between the two limits.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> when no such hex exists.</para>
    /// </remarks>
    /// <param name="type">The defender's type.</param>
    /// <param name="airport">Whether the defender's hex keeps its airport.</param>
    /// <param name="near">The smallest distance of the attacker hex.</param>
    /// <param name="far">The largest distance of the attacker hex.</param>
    private static (CombatLedger Ledger, MatchUnit Defender, HexCell Attacker) Start(UnitType type, bool airport, int near, int far)
    {
        OrderFixture fixture = OrderFixture.Start(false);
        MatchUnit defender = MercenaryFixture.Unit(fixture.State, Owner.Of(new AgentWars.Core.Seats.SeatId(2)), fixture.State.Seats[1].Code, type, fixture.Base, 91);
        MatchState state = fixture.State with { Units = [.. fixture.State.Units, defender] };
        if (!airport)
        {
            state = state with { Infrastructure = state.Infrastructure.Remove(fixture.Base) };
        }

        HexCell attacker = fixture.Map.Hexes.Keys.Order().First(cell => (near == 0 || !HexRange.IsWithin(fixture.Base, cell, near - 1)) && HexRange.IsWithin(fixture.Base, cell, far));
        return (new CombatLedger(fixture.Map, state, new ScriptedRandomSource(0.5)), defender, attacker);
    }

    /// <summary>Infantry never fires back, whatever the distance.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic infantry case at distance 1.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfantryCannotFireBackAtDistanceOne()
    {
        (CombatLedger ledger, MatchUnit defender, HexCell attacker) = Start(UnitType.Infantry, true, 1, 1);
        Assert.False(RangedFire.CanReturnFire(ledger, defender, [attacker]));
    }

    /// <summary>Armor fires back at an adjacent hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic armor case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True at distance 1, false at distance 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorFiresBackAtDistanceOneOnly()
    {
        (CombatLedger ledger, MatchUnit defender, HexCell attacker) = Start(UnitType.Armor, true, 1, 1);
        Assert.True(RangedFire.CanReturnFire(ledger, defender, [attacker]));
        (CombatLedger far, MatchUnit armor, HexCell distant) = Start(UnitType.Armor, true, 3, 3);
        Assert.False(RangedFire.CanReturnFire(far, armor, [distant]));
    }

    /// <summary>A ship does not fire back at distance 3.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic naval case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: False at distance 3, true at distance 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANavalUnitCannotFireBackAtDistanceThree()
    {
        (CombatLedger ledger, MatchUnit defender, HexCell attacker) = Start(UnitType.Naval, true, 3, 3);
        Assert.False(RangedFire.CanReturnFire(ledger, defender, [attacker]));
        (CombatLedger near, MatchUnit ship, HexCell two) = Start(UnitType.Naval, true, 2, 2);
        Assert.True(RangedFire.CanReturnFire(near, ship, [two]));
    }

    /// <summary>An air unit with an airport fires back within strike range.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the three strategic air cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True within range with an airport, false without one, and false beyond range even with one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitNeedsAnAirportAndStrikeRange()
    {
        (CombatLedger with, MatchUnit air, HexCell near) = Start(UnitType.Air, true, 1, 1);
        Assert.True(RangedFire.CanReturnFire(with, air, [near]));
        (CombatLedger without, MatchUnit bare, HexCell nearBare) = Start(UnitType.Air, false, 1, 1);
        Assert.False(RangedFire.CanReturnFire(without, bare, [nearBare]));
        (CombatLedger distant, MatchUnit far, HexCell beyond) = Start(UnitType.Air, true, CombatValues.AirStrikeRange + 1, CombatValues.AirStrikeRange + 1);
        Assert.False(RangedFire.CanReturnFire(distant, far, [beyond]));
    }

    /// <summary>Any attacker hex in reach is enough.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the any-hex helper of the reference.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True when one of several hexes is in reach, false when none is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneHexInReachIsEnough()
    {
        (CombatLedger ledger, MatchUnit defender, HexCell near) = Start(UnitType.Armor, true, 1, 1);
        (_, _, HexCell far) = Start(UnitType.Armor, true, 3, 3);
        Assert.True(RangedFire.CanReturnFire(ledger, defender, [far, near]));
        Assert.False(RangedFire.CanReturnFire(ledger, defender, [far]));
        Assert.False(RangedFire.CanReturnFire(ledger, defender, []));
    }
}
