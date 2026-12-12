namespace AgentWars.Core.Fog;

/// <summary>What a seat knows of one hex.</summary>
/// <remarks>
/// <para>Purpose: Says whether the hex is in sight now and when it was last seen. A hex that a seat has never seen has no entry.</para>
/// <para>When to use: In a seat's intel.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsVisible">Whether the hex is in sight this turn.</param>
/// <param name="LastSeenTurn">The last turn on which the hex was seen or traversed.</param>
public readonly record struct HexIntel(bool IsVisible, int LastSeenTurn);
