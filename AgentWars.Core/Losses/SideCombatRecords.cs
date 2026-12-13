using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>Builds the combat record of each side from the notes of recent turns.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's buildSideCombatRecords.</para>
/// <para>When to use: When a briefing tells a commander how each side has treated it.</para>
/// <para>Expected outcome: A record for each side, or nothing when there are no turns.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideCombatRecords
{
    /// <summary>Builds the records.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each briefing.</para>
    /// <para>Expected outcome: The set, or null for no turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The commander's owner.</param>
    /// <param name="sides">The other sides.</param>
    /// <param name="turns">The turns, oldest first.</param>
    public static SideCombatRecordSet? Build(Owner own, IEnumerable<Owner> sides, IReadOnlyList<CombatRecordTurn> turns)
    {
        ArgumentNullException.ThrowIfNull(sides);
        ArgumentNullException.ThrowIfNull(turns);
        GameLog.Debug("Building side combat records over {0} turns", turns.Count);
        if (turns.Count == 0)
        {
            return null;
        }

        return new SideCombatRecordSet(turns.Min(turn => turn.TurnNumber), turns.Max(turn => turn.TurnNumber), [.. sides.Select(side => RecordFor(own, side, turns))]);
    }

    /// <summary>Tells whether a lost unit is credited to a side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's isCreditedTo: the side is among the owners responsible.</para>
    /// <para>When to use: By RecordFor.</para>
    /// <para>Expected outcome: True when it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The lost unit.</param>
    /// <param name="side">The side.</param>
    private static bool IsCreditedTo(LostUnit unit, Owner side) => unit.Attribution?.Responsible is { } owners && owners.Contains(side);

    /// <summary>Builds the record of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's recordFor.</para>
    /// <para>When to use: By Build.</para>
    /// <para>Expected outcome: The record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The commander's owner.</param>
    /// <param name="side">The side.</param>
    /// <param name="turns">The turns.</param>
    private static SideCombatRecord RecordFor(Owner own, Owner side, IReadOnlyList<CombatRecordTurn> turns)
    {
        CombatLossCounts yours = CombatLossCounts.Zero;
        CombatLossCounts theirs = CombatLossCounts.Zero;
        int? destroyed = null;
        int? attacked = null;
        int? struck = null;
        static int Later(int? current, int turn) => current is null || turn > current ? turn : current.Value;
        foreach (CombatRecordTurn turn in turns)
        {
            void CountYours(CombatRecordCategory category)
            {
                yours = yours.With(category);
                destroyed = Later(destroyed, turn.TurnNumber);
                if (category is CombatRecordCategory.ResponsibleAttacked or CombatRecordCategory.CloseCombat)
                {
                    attacked = Later(attacked, turn.TurnNumber);
                }

                if (category == CombatRecordCategory.ResponsibleAttacked)
                {
                    struck = Later(struck, turn.TurnNumber);
                }
            }

            foreach (LossBucket bucket in LossBuckets.All)
            {
                CombatRecordCategory category = CombatRecordCategories.Of(bucket);
                foreach (LostUnit unit in turn.OwnLosses.Of(bucket).Where(unit => IsCreditedTo(unit, side)))
                {
                    CountYours(category);
                }

                foreach (LostUnit unit in turn.OtherLosses.Of(bucket).Where(unit => unit.Attribution?.Owner == side && IsCreditedTo(unit, own)))
                {
                    theirs = theirs.With(category);
                }
            }

            foreach (LostUnit unit in turn.BattleLosses)
            {
                if (unit.Attribution?.Owner == own && IsCreditedTo(unit, side))
                {
                    CountYours(CombatRecordCategory.CloseCombat);
                }

                if (unit.Attribution?.Owner == side && IsCreditedTo(unit, own))
                {
                    theirs = theirs.With(CombatRecordCategory.CloseCombat);
                }
            }
        }

        return new SideCombatRecord(side, yours, theirs, destroyed, attacked, struck);
    }
}
