namespace AgentWars.Core.Battles.Fire;

/// <summary>What a mountain on the line does to one ranged shot.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>tacticalMountainLosBlockedState</c> result: whether the rule applies to the shooter's type, whether the shot is blocked, and whether no line could be traced at all.</para>
/// <para>When to use: When a ranged order is checked, so that a failed trace can be logged apart from a mountain.</para>
/// <para>Expected outcome: A value; a failed trace always blocks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Applies">Whether the shooter's type is subject to mountain line of sight (air, armor, naval).</param>
/// <param name="Blocked">Whether a mountain lies strictly between the cells, or no line could be traced.</param>
/// <param name="TraceFailed">Whether no line could be derived between the cells.</param>
public readonly record struct LineOfSight(bool Applies, bool Blocked, bool TraceFailed);
