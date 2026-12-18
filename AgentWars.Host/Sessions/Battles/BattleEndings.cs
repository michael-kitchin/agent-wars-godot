using AgentWars.Core.Battles;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Says whether and how an open battle ends.</summary>
/// <remarks>
/// <para>Purpose: Holds the small questions about a battle's shape that the runner asks when a battle ends.</para>
/// <para>When to use: By <see cref="BattleRunner"/>.</para>
/// <para>Expected outcome: Answers only, with no change to a state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BattleEndings
{
    /// <summary>Tells whether a human party has been wiped out or has won.</summary>
    /// <remarks>
    /// <para>Purpose: A battle with a human ends when one side has no unit left, as the reference ends it.</para>
    /// <para>When to use: After each beat.</para>
    /// <para>Expected outcome: True for a battle with a human whose outcome is no longer ongoing. Two-party battles end by their own reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle after the beat.</param>
    public static bool WipedOut(Battle battle) =>
        battle.Parties.Shape == BattleShape.WithHuman && TacticalAnnihilation.ShouldEnd(battle.SubUnits.Select(unit => unit.Owner), battle.Parties.Lead);

    /// <summary>The way a battle ends, by who fights it.</summary>
    /// <remarks>
    /// <para>Purpose: Two parties that are both seats end by the two-party rule, and a human against the rest by the human rule.</para>
    /// <para>When to use: When the battle ends.</para>
    /// <para>Expected outcome: The mode to give <see cref="BattleRunner.End"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    public static BattleEndMode ModeOf(Battle battle) => battle.Parties.Shape == BattleShape.TwoParty ? BattleEndMode.TwoParty : BattleEndMode.Human;
}
