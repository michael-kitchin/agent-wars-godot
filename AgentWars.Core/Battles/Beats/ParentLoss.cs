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
            (current, ImmutableArray<MatchUnit> removed) = Delete(current, parentId);
            destroyed.AddRange(removed);
        }

        return (current, [.. destroyed]);
    }

    /// <summary>Deletes one strategic parent and the cargo it carried.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>deleteStrategicParentUnitAndApplyTransportOutcome</c>: the parent goes, and when it is a naval or air carrier the land units aboard it go with it.</para>
    /// <para>When to use: When a battle phase or a bailout removes a whole parent.</para>
    /// <para>Expected outcome: The state without them and the removed units, the parent first. Nothing changes when the parent is already gone.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="parentId">The parent to delete.</param>
    public static (MatchState State, ImmutableArray<MatchUnit> Removed) Delete(MatchState state, UnitId parentId)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Units.FirstOrDefault(unit => unit.Id == parentId) is not { } parent)
        {
            return (state, []);
        }

        MatchState without = state with { Units = [.. state.Units.Where(unit => unit.Id != parentId)] };
        (MatchState current, ImmutableArray<(MatchUnit Passenger, UnitId Carrier)> cargo) = parent.Type is UnitType.Naval or UnitType.Air ? Cargo.RemovePassengers(without, [parentId]) : (without, []);
        return (current, [parent, .. cargo.Select(row => row.Passenger)]);
    }
}
