namespace AgentWars.Core.State;

/// <summary>The numbers a seat has used for one unit type.</summary>
/// <remarks>
/// <para>Purpose: Remembers the last unit number and the last display number, so a new unit never takes the ID of one that was lost.</para>
/// <para>When to use: In a match seat, one for each unit type that it has formed.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LastOrdinal">The number in the last unit ID that the seat gave to this type.</param>
/// <param name="LastDisplayOrder">The last display number that the seat gave to this type.</param>
public readonly record struct UnitSequence(int LastOrdinal, int LastDisplayOrder);
