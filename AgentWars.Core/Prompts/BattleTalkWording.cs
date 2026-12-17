namespace AgentWars.Core.Prompts;

/// <summary>What a battle adds to the rule block of messages.</summary>
/// <remarks>
/// <para>Purpose: Carries the two gates of the reference's <c>sideMessageRuleBlock</c> that only a battle reads, so the block can name the Messages section's agreement record and shot count.</para>
/// <para>When to use: Given to <see cref="SideMessageRuleText.Block"/> by the coaching text of a battle.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Truce">Whether the battle is between two commanders that may talk, so the block names the Messages section's battle content.</param>
/// <param name="Agreements">Whether the Messages section lists agreements in a battle, or only the last beat's shot count.</param>
public sealed record BattleTalkWording(bool Truce, bool Agreements);
