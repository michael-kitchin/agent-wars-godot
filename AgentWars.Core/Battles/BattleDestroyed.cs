using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>Keeps the list of the units a battle has destroyed.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>recordDestroyedBattleParents</c> and <c>describeDestroyedBattleParents</c>: both delete sites share one list, and the same units go into every commander's loss notes.</para>
/// <para>When to use: After a battle phase or a bailout deletes parents.</para>
/// <para>Expected outcome: A state and battle that hold the new units once each.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleDestroyed
{
    /// <summary>Describes removed units from the roster that still held them.</summary>
    /// <remarks>
    /// <para>Purpose: Display names have to be read before the units are deleted.</para>
    /// <para>When to use: Before the delete, with the roster as it was.</para>
    /// <para>Expected outcome: One described unit for each removed unit, with the name from the roster.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="removed">The removed units.</param>
    /// <param name="roster">The units before the delete.</param>
    public static IReadOnlyList<DestroyedBattleParent> Describe(IEnumerable<MatchUnit> removed, IEnumerable<MatchUnit> roster)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ArgumentNullException.ThrowIfNull(roster);
        IReadOnlyDictionary<UnitId, string> names = UnitDisplayNames.Lookup(roster);
        return [.. removed.Select(unit => new DestroyedBattleParent(unit, names.TryGetValue(unit.Id, out string? name) ? name : UnitLabels.Of(unit.Id, unit.DisplayOrder)))];
    }

    /// <summary>Appends the units a delete removed.</summary>
    /// <remarks>
    /// <para>Purpose: New ids are kept in order, an id already recorded is skipped, and the new units go into the loss notes of every active AI seat.</para>
    /// <para>When to use: After a battle phase or a bailout deletes parents.</para>
    /// <para>Expected outcome: The battle holds the new units, and the state holds their loss notes. An empty list changes nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="units">The removed units.</param>
    public static (MatchState State, Battle Battle) Record(MatchState state, Battle battle, IReadOnlyList<DestroyedBattleParent> units)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(units);
        HashSet<UnitId> known = [.. battle.DestroyedParents.Select(parent => parent.Id)];
        DestroyedBattleParent[] added = [.. units.Where(unit => known.Add(unit.Id))];
        if (added.Length == 0)
        {
            return (state, battle);
        }

        return (BattleLossNotes.Write(state, battle, added), battle with { DestroyedParents = [.. battle.DestroyedParents, .. added] });
    }
}
