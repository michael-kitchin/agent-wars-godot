namespace AgentWars.Core.Battles;

/// <summary>How a battle session is closed.</summary>
/// <remarks>
/// <para>Purpose: The three modes of the reference's <c>endTacticalBattleSessionCore</c>.</para>
/// <para>When to use: As the mode of <see cref="BattleSession.End"/>.</para>
/// <para>Expected outcome: One of the three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleEndMode
{
    /// <summary>Closes the battle and removes no parent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>none</c> mode, for a battle that ended by itself.</para>
    /// <para>When to use: When a battle is dropped or has run its course.</para>
    /// <para>Expected outcome: The transports are restored and the battle is cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Plain,

    /// <summary>Closes a battle with a human and removes the weakened parents.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>human</c> mode: the voluntary exit of the human.</para>
    /// <para>When to use: When the human leaves the battle.</para>
    /// <para>Expected outcome: Parents with fewer than half their sub-units left are removed, when both sides still have a sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Human,

    /// <summary>Closes a battle of two parties and removes the weakened parents.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>twoParty</c> mode: idle, a commander's exit or the exit control.</para>
    /// <para>When to use: When a battle of two AI seats ends before one is wiped out.</para>
    /// <para>Expected outcome: As <see cref="Human"/>, but only while both parties still have a sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TwoParty,
}
