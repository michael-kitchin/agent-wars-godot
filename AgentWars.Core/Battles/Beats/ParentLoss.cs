using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>Removes the strategic units that a phase left with no sub-unit.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>syncStrategicUnitsDbWhenTacticalParentsEliminated</c> and <c>deleteStrategicParentUnitAndApplyTransportOutcome</c>.</para>
/// <para>When to use: After a phase of a beat filtered the sub-units of the battle.</para>
/// <para>Expected outcome: A unit with no sub-unit left leaves the match, and a lost carrier takes the units aboard it along.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ParentLoss
{
    /// <summary>Deletes each parent that had a sub-unit before the phase and has none after it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the strategic roster in step with the battle.</para>
    /// <para>When to use: After the air and ranged phase, the ferry phase and melee.</para>
    /// <para>Expected outcome: The new state and the units that were deleted, each parent in id order followed by the cargo it carried. A parent that is not in the roster is skipped.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="before">The sub-units before the phase.</param>
    /// <param name="after">The sub-units after the phase.</param>
    public static (MatchState State, ImmutableArray<MatchUnit> Destroyed) Sync(MatchState state, IEnumerable<SubUnit> before, IEnumerable<SubUnit> after)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        HashSet<UnitId> remaining = [.. after.Select(unit => unit.Parent)];
        IEnumerable<UnitId> eliminated = before.Select(unit => unit.Parent).Distinct().Where(parent => !remaining.Contains(parent)).OrderBy(parent => parent.ToString(), StringComparer.Ordinal);
        GameLog.Debug("Syncing the parents that a battle phase eliminated");
        MatchState current = state;
        List<MatchUnit> destroyed = [];
        foreach (UnitId parentId in eliminated)
        {
            if (current.Units.FirstOrDefault(unit => unit.Id == parentId) is not { } parent)
            {
                continue;
            }

            destroyed.Add(parent);
            MatchState without = current with { Units = [.. current.Units.Where(unit => unit.Id != parentId)] };
            (current, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = parent.Type is UnitType.Naval or UnitType.Air ? Cargo.RemovePassengers(without, [parentId]) : (without, []);
            destroyed.AddRange(cargo.Select(row => row.Passenger));
        }

        return (current, [.. destroyed]);
    }
}
