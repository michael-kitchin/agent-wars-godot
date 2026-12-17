using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>The rules for units that ride on ships and air units.</summary>
/// <remarks>
/// <para>Purpose: Ports the cargo effects of the reference: who sits out a fight, what is lost with a carrier, and how cargo follows its carrier.</para>
/// <para>When to use: By fights, strikes, drops, payroll, hires and dismissals.</para>
/// <para>Expected outcome: Pure functions of the state. A carrier that is no longer in the state does not count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Cargo
{
    /// <summary>Lists the units aboard a carrier.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the passengers of one ship or air unit.</para>
    /// <para>When to use: When a carrier is lost, dismissed or paid.</para>
    /// <para>Expected outcome: The passengers in creation order, which is the order of <see cref="MatchState.Units"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="carrier">The carrier's ID.</param>
    public static ImmutableArray<MatchUnit> Passengers(MatchState state, UnitId carrier)
    {
        ArgumentNullException.ThrowIfNull(state);
        return [.. state.Units.Where(unit => unit.Carrier == carrier)];
    }

    /// <summary>Tells whether a land unit takes no part in fights.</summary>
    /// <remarks>
    /// <para>Purpose: A passenger of an air unit sits out, and so does a passenger of a ship while its own hex is water. A passenger of a ship in a land hex fights. A carrier that is gone does not count.</para>
    /// <para>When to use: When fighters are chosen.</para>
    /// <para>Expected outcome: False for a unit that is not aboard.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The land unit.</param>
    public static bool SitsOut(GameMap map, MatchState state, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        MatchUnit? carrier = LivingCarrier(state, unit);
        return carrier is not null && (carrier.Type == UnitType.Air || (carrier.Type == UnitType.Naval && map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water));
    }

    /// <summary>Tells whether a land unit rides in a living air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Such a unit cannot be given a move order.</para>
    /// <para>When to use: When orders are checked.</para>
    /// <para>Expected outcome: False for a unit that is not aboard, and for one whose carrier is gone.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The land unit.</param>
    public static bool RidesInAir(MatchState state, MatchUnit unit)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(unit);
        return LivingCarrier(state, unit)?.Type == UnitType.Air;
    }

    /// <summary>Removes the passengers of lost carriers.</summary>
    /// <remarks>
    /// <para>Purpose: A ship or air unit that is lost takes its cargo with it, at the end of the step that lost it.</para>
    /// <para>When to use: After a strike phase or a ranged phase, and at once for an air unit lost on the ground or shot down in a drop.</para>
    /// <para>Expected outcome: The new state and the lost passengers with their carrier, in the order of the carriers. A passenger that is already gone is skipped.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="lostCarriers">The IDs of the carriers that were lost.</param>
    public static (MatchState State, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> Lost) RemovePassengers(MatchState state, IEnumerable<UnitId> lostCarriers)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(lostCarriers);
        GameLog.Debug("Removing the cargo of lost carriers");
        ImmutableArray<(MatchUnit Passenger, UnitId Carrier)>.Builder lost = ImmutableArray.CreateBuilder<(MatchUnit, UnitId)>();
        HashSet<UnitId> gone = [];
        foreach (UnitId carrier in lostCarriers)
        {
            foreach (MatchUnit passenger in Passengers(state, carrier))
            {
                if (gone.Add(passenger.Id))
                {
                    lost.Add((passenger, carrier));
                }
            }
        }

        return (state with { Units = [.. state.Units.Where(unit => !gone.Contains(unit.Id))] }, lost.ToImmutable());
    }

    /// <summary>Puts every passenger on the hex of its carrier.</summary>
    /// <remarks>
    /// <para>Purpose: A carrier that moved takes its cargo along.</para>
    /// <para>When to use: After movement, and after a ferry or an air drop.</para>
    /// <para>Expected outcome: A passenger whose carrier is gone stays where it is.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    public static MatchState Follow(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Dictionary<UnitId, MatchUnit> byId = state.Units.ToDictionary(unit => unit.Id);
        return PreviousHexMemory.Record(state, state with
        {
            Units = [.. state.Units.Select(unit => unit.Carrier is { } carrier && byId.TryGetValue(carrier, out MatchUnit? ship) && ship.Cell != unit.Cell ? unit with { Cell = ship.Cell } : unit)],
        });
    }

    /// <summary>Finds a unit's carrier if it is still in the state.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the rule that a missing carrier does not count.</para>
    /// <para>When to use: By <see cref="SitsOut"/> and <see cref="RidesInAir"/>.</para>
    /// <para>Expected outcome: The carrier, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="unit">The land unit.</param>
    private static MatchUnit? LivingCarrier(MatchState state, MatchUnit unit) =>
        unit.Carrier is { } id ? state.Units.FirstOrDefault(candidate => candidate.Id == id) : null;
}
