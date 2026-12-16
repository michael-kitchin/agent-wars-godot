namespace AgentWars.Core.Battles;

/// <summary>How the two parties of a battle are arranged.</summary>
/// <remarks>
/// <para>Purpose: The reference has two shapes. In a battle with a human, the human acts and the other owner is the opposing party. In an AI-only battle, a lead and an opposing party act the same way and the beat runner treats them alike. The port gives a battle between two humans the second shape.</para>
/// <para>When to use: In <see cref="BattleParties.Shape"/>.</para>
/// <para>Expected outcome: The shape decides who is consulted, who is swept and how a battle may end.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleShape
{
    /// <summary>One human seat against the other owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's human battle, which has no lead party.</para>
    /// <para>When to use: For a battle that a human fights against an AI seat or Neutral.</para>
    /// <para>Expected outcome: The human is the lead of the pair, and the other owner is the opposing party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    WithHuman = 0,

    /// <summary>A lead and an opposing party, with no human among them in the reference's sense.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's AI-only battle, and the port's battle between two humans.</para>
    /// <para>When to use: For a battle between two AI seats, or two humans.</para>
    /// <para>Expected outcome: Both parties plan alike, and the lower seat is the lead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TwoParty = 1,
}
