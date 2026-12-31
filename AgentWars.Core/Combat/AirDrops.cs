using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>Resolves the air drops of a turn.</summary>
/// <remarks>
/// <para>Purpose: An air unit flies its infantry to the target. The defenders' anti-air fire may shoot it down with all its cargo. Otherwise the infantry land and the air unit returns to its base.</para>
/// <para>When to use: After air strikes, before ranged fire.</para>
/// <para>Expected outcome: Landed infantry or lost units, and one record for each drop that was carried out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AirDrops
{
    /// <summary>Resolves the drops.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the list. A drop whose unit is gone, whose check fails again or that carries no infantry is skipped without a draw. Each defender that can fire rolls a die from 1 to 20 against its own hit number, until one hits. The reference gave this fire the raw random number from 0 to 1, so the first defender that could fire always shot the drop down with exactly one draw.</para>
    /// <para>When to use: Once per turn.</para>
    /// <para>Expected outcome: The ledger holds the new state, the dice and the drop records.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="drops">The drops of all owners in the order they were given.</param>
    public static void Resolve(CombatLedger ledger, IEnumerable<AirDropOrder> drops)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(drops);
        GameLog.Debug("Resolving the air drops of turn {0}", ledger.State.TurnNumber);
        foreach (AirDropOrder drop in drops)
        {
            MatchUnit? carrier = ledger.State.Units.FirstOrDefault(unit => unit.Id == drop.Unit);
            if (carrier is null || AirRules.CheckForOwner(ledger.Map, ledger.State, drop) is not null)
            {
                continue;
            }

            List<MatchUnit> infantry = [.. Cargo.Passengers(ledger.State, carrier.Id).OrderBy(unit => unit.Id.ToString(), StringComparer.Ordinal)];
            if (infantry.Count > 0)
            {
                Drop(ledger, carrier, drop.Target, infantry);
            }
        }
    }

    /// <summary>Carries out one drop.</summary>
    /// <remarks>
    /// <para>Purpose: The defenders are the other owners' units in the target hex, without the land units that sit out. Each that can fire rolls until the air unit is destroyed, and a unit that survives lands its infantry whole.</para>
    /// <para>When to use: By <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: The ledger is updated.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="carrier">The air unit.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="infantry">The infantry aboard, in text order.</param>
    private static void Drop(CombatLedger ledger, MatchUnit carrier, HexCell target, List<MatchUnit> infantry)
    {
        MatchState state = ledger.State;
        List<MatchUnit> defenders = [.. state.Units.Where(unit => unit.Cell == target && unit.Owner != carrier.Owner && (unit.Type is not (UnitType.Infantry or UnitType.Armor) || !Cargo.SitsOut(ledger.Map, state, unit)))];
        ledger.NoteFight(carrier.Id, AntiAirFire.HasShooter(defenders));
        if (defenders.Count > 0 && AntiAirFire.Roll(ledger, target, defenders, carrier) is { } shooter)
        {
            ImmutableArray<MatchUnit> aboard = [.. Cargo.Passengers(state, carrier.Id)];
            CombatLosses.RemoveKeepingCargo(ledger, carrier, target, LossCause.AntiAir, shooter.Owner);
            ledger.LostCarriers.RemoveAll(row => row.Carrier == carrier.Id);
            ledger.State = Cargo.RemovePassengers(ledger.State, [carrier.Id]).State;
            foreach (MatchUnit unit in aboard)
            {
                ledger.Losses.Add(new UnitLoss(unit.Id, unit.Owner, unit.Cell, LossCause.DropLost, shooter.Owner));
                ledger.CarrierOfCargo[unit.Id] = carrier.Id;
            }

            ledger.Drops.Add(new AirDropRecord(carrier.Id, carrier.Owner, carrier.Cell, target, false, []));
            ledger.Flights.Add(new FlightRecord { Unit = carrier.Id, Owner = carrier.Owner, From = carrier.Cell, To = target, Returns = false, Landed = [], AttackDie = null, Aboard = [.. infantry.Select(unit => unit.Id)] });
            return;
        }

        HashSet<UnitId> landing = [.. infantry.Select(unit => unit.Id)];
        // Built from the ledger's state, not the snapshot above, so that the carrier keeps the damage the anti-air fire just did.
        ledger.State = ledger.State with { Units = [.. ledger.State.Units.Select(unit => landing.Contains(unit.Id) ? unit with { Carrier = null, Cell = target } : unit)] };
        ledger.Drops.Add(new AirDropRecord(carrier.Id, carrier.Owner, carrier.Cell, target, true, [.. infantry.Select(unit => unit.Id)]));
        ledger.Flights.Add(new FlightRecord { Unit = carrier.Id, Owner = carrier.Owner, From = carrier.Cell, To = target, Returns = true, Landed = [.. infantry.Select(unit => unit.Id)], AttackDie = null, Aboard = [.. infantry.Select(unit => unit.Id)] });
    }
}
