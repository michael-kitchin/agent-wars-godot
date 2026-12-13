using System.Collections.Immutable;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Mercenaries;

/// <summary>Ports the carrier cases of the reference's mercenary payroll tests.</summary>
/// <remarks>
/// <para>Purpose: Guards the groups of a loaded carrier, the riders that never desert, and the credits left.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The results of <c>mercenaryPayroll.test.ts</c> for ships, air units and riders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CarrierPayrollTests
{
    /// <summary>Makes a unit ID of the first AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Short names for the cases below, where a larger number sorts after a smaller one.</para>
    /// <para>When to use: By the helpers below.</para>
    /// <para>Expected outcome: An infantry ID, or a ship ID when asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The unit number.</param>
    /// <param name="type">The unit type.</param>
    private static UnitId Id(int number, UnitType type = UnitType.Infantry) => new(new SideCode(SeatKind.Ai, 1), type, number);

    /// <summary>Makes a mercenary that is not aboard anything.</summary>
    /// <remarks>
    /// <para>Purpose: A walker.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A unit with no carrier and no cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit.</param>
    /// <param name="upkeep">Its upkeep.</param>
    private static PayrollUnit Walker(UnitId id, int upkeep) => new(id, upkeep);

    /// <summary>Makes a mercenary carrier with cargo.</summary>
    /// <remarks>
    /// <para>Purpose: A ship or an air unit with the units aboard.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A unit whose cargo is the given IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The carrier.</param>
    /// <param name="upkeep">Its upkeep.</param>
    /// <param name="cargo">The units aboard.</param>
    private static PayrollUnit Carrier(UnitId id, int upkeep, params UnitId[] cargo) => new(id, upkeep) { Cargo = [.. cargo] };

    /// <summary>Makes a mercenary aboard a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A rider, or a member of a listed carrier's group.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A unit with a carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The unit.</param>
    /// <param name="upkeep">Its upkeep.</param>
    /// <param name="carrier">The carrier.</param>
    private static PayrollUnit Aboard(UnitId id, int upkeep, UnitId carrier) => new(id, upkeep) { Carrier = carrier };

    /// <summary>A short treasury deserts the walker first and stops when the rest fits.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order of the walkers pool before the carrier pool.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the walker deserts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortTreasuryDesertsTheWalkerBeforeTheShip()
    {
        PayrollResult result = Payroll.Settle([Walker(Id(1), 8), Carrier(Id(2, UnitType.Naval), 8, Id(3))], 10, 4, new SeededRandomSources());
        Assert.Equal([Id(1)], result.Deserters);
    }

    /// <summary>Credits of 10 keep the cheaper loaded ship and desert the walker and the dear ship with its cargo.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the group choice for twelve seeds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The walker, the dear ship and its cargo desert.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCheaperLoadedShipStays()
    {
        UnitId walk = Id(1);
        UnitId cheap = Id(2, UnitType.Naval);
        UnitId dear = Id(3, UnitType.Naval);
        UnitId cheapCargo = Id(4);
        UnitId dearCargo = Id(5);
        for (uint seed = 1; seed <= 12; seed++)
        {
            PayrollResult result = Payroll.Settle([Walker(walk, 6), Carrier(cheap, 6, cheapCargo), Carrier(dear, 20, dearCargo)], 10, seed, new SeededRandomSources());
            Assert.Equal(new HashSet<UnitId> { walk, dear, dearCargo }, [.. result.Deserters]);
        }
    }

    /// <summary>A walker stays and unpaid riders are forgiven down to zero.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rider upkeep that is subtracted from the credits left.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Nobody deserts and the credits left are 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RidersAreForgivenDownToZero()
    {
        PayrollResult result = Payroll.Settle([Walker(Id(1), 3), Aboard(Id(2), 13, Id(9, UnitType.Naval))], 10, 2, new SeededRandomSources());
        Assert.Empty(result.Deserters);
        Assert.Equal(0, result.CreditsAfter);
        PayrollResult forgiven = Payroll.Settle([Aboard(Id(2), 9, Id(9, UnitType.Naval))], 0, 1, new SeededRandomSources());
        Assert.Empty(forgiven.Deserters);
        Assert.Equal(0, forgiven.CreditsAfter);
    }

    /// <summary>A loaded ship deserts with all its cargo, mercenary or not.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the group of a carrier with a passenger that is not a mercenary.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship and both cargo units desert.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadedShipDesertsWithAllItsCargo()
    {
        UnitId ship = Id(1, UnitType.Naval);
        UnitId merc = Id(2);
        UnitId regular = Id(3);
        PayrollResult result = Payroll.Settle([Carrier(ship, 5, merc, regular), Walker(merc, 3)], 0, 1, new SeededRandomSources());
        Assert.Contains(ship, result.Deserters);
        Assert.Contains(regular, result.Deserters);
    }

    /// <summary>A mercenary air unit deserts with its cargo, in that order.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the order of the group's units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air unit and then its cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitDesertsWithItsCargo()
    {
        PayrollResult result = Payroll.Settle([Carrier(Id(1, UnitType.Air), 5, Id(2))], 0, 1, new SeededRandomSources());
        Assert.Equal([Id(1, UnitType.Air), Id(2)], result.Deserters);
    }

    /// <summary>A mercenary aboard a mercenary ship deserts only with that ship.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the ship's group holds the rider's upkeep.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The walker deserts while credits 10 pay the ship's group, and ship and rider desert at 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMercenaryAboardAMercenaryShipDesertsOnlyWithIt()
    {
        UnitId ship = Id(1, UnitType.Naval);
        UnitId rider = Id(2);
        PayrollResult kept = Payroll.Settle([Carrier(ship, 3, rider), Aboard(rider, 3, ship), Walker(Id(3), 13)], 10, 3, new SeededRandomSources());
        Assert.Equal([Id(3)], kept.Deserters);
        PayrollResult lost = Payroll.Settle([Carrier(ship, 3, rider), Aboard(rider, 3, ship)], 0, 3, new SeededRandomSources());
        Assert.Equal([ship, rider], lost.Deserters);
    }
}
