using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Removes units from the state during combat and records the loss.</summary>
/// <remarks>
/// <para>Purpose: One place for the loss of a unit, so each step removes the cargo of a lost carrier in the same way.</para>
/// <para>When to use: By every step that destroys a unit.</para>
/// <para>Expected outcome: The units and their passengers leave the state, and the ledger holds a row for each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CombatLosses
{
    /// <summary>Removes units, with the cargo that they carry, and records the losses.</summary>
    /// <remarks>
    /// <para>Purpose: The units are lost for the cause. Their passengers are lost as cargo of a lost carrier, in the order of their carriers.</para>
    /// <para>When to use: When a missile, strike or fight destroys units.</para>
    /// <para>Expected outcome: Rows in the ledger, the state without the units, and the passengers that went with them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="units">The lost units, in the order of the loss.</param>
    /// <param name="cell">The hex recorded for the loss.</param>
    /// <param name="cause">What took the units.</param>
    /// <param name="by">The owner responsible, or null.</param>
    public static ImmutableArray<MatchUnit> Remove(CombatLedger ledger, IReadOnlyList<MatchUnit> units, HexCell cell, LossCause cause, Owner? by)
    {
        if (units.Count == 0)
        {
            return [];
        }

        HashSet<UnitId> gone = [.. units.Select(unit => unit.Id)];
        MatchState without = ledger.State with { Units = [.. ledger.State.Units.Where(unit => !gone.Contains(unit.Id))] };
        (MatchState rest, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = Cargo.RemovePassengers(without, units.Select(unit => unit.Id));
        ledger.State = rest with { StandingOrders = ledger.State.StandingOrders.RemoveRange(gone.Concat(cargo.Select(row => row.Passenger.Id))) };
        foreach (MatchUnit unit in units)
        {
            ledger.Losses.Add(new UnitLoss(unit.Id, unit.Owner, cell, cause, by));
        }

        foreach ((MatchUnit passenger, _) in cargo)
        {
            ledger.Losses.Add(new UnitLoss(passenger.Id, passenger.Owner, cell, LossCause.CarrierLost, by));
        }

        return [.. cargo.Select(row => row.Passenger)];
    }

    /// <summary>Removes one carrier and leaves its cargo in the state until the phase ends.</summary>
    /// <remarks>
    /// <para>Purpose: Air strikes take their cargo only after the last strike, so the passengers are still units for the strikes between.</para>
    /// <para>When to use: When a strike or anti-air fire removes one unit.</para>
    /// <para>Expected outcome: The unit is gone, its loss is recorded and it is remembered as a lost carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="unit">The lost unit.</param>
    /// <param name="cell">The hex recorded for the loss.</param>
    /// <param name="cause">What took the unit.</param>
    /// <param name="by">The owner responsible, or null.</param>
    public static void RemoveKeepingCargo(CombatLedger ledger, MatchUnit unit, HexCell cell, LossCause cause, Owner? by)
    {
        ledger.State = ledger.State with
        {
            Units = [.. ledger.State.Units.Where(candidate => candidate.Id != unit.Id)],
            StandingOrders = ledger.State.StandingOrders.Remove(unit.Id),
        };
        ledger.Losses.Add(new UnitLoss(unit.Id, unit.Owner, cell, cause, by));
        ledger.LostCarriers.Add(unit.Id);
    }

    /// <summary>Removes the cargo of the carriers lost so far.</summary>
    /// <remarks>
    /// <para>Purpose: Cleans up after a phase, in the order the carriers were lost.</para>
    /// <para>When to use: After the last strike or drop.</para>
    /// <para>Expected outcome: The passengers are gone and recorded as cargo of a lost carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    public static void RemoveStrandedCargo(CombatLedger ledger)
    {
        (MatchState rest, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = Cargo.RemovePassengers(ledger.State, ledger.LostCarriers);
        ledger.State = rest with { StandingOrders = rest.StandingOrders.RemoveRange(cargo.Select(row => row.Passenger.Id)) };
        foreach ((MatchUnit passenger, _) in cargo)
        {
            ledger.Losses.Add(new UnitLoss(passenger.Id, passenger.Owner, passenger.Cell, LossCause.CarrierLost, null));
        }

        ledger.LostCarriers.Clear();
    }
}
