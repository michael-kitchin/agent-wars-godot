namespace AgentWars.Core.State;

/// <summary>That a person held an AI seat before, and the name they used.</summary>
/// <remarks>
/// <para>Purpose: Lets a later load give the seat back to a person with their nickname.</para>
/// <para>When to use: In <see cref="MatchSeat.FormerPlayer"/> after a human seat is handed to the AI. It is never sent to a client.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Nickname">The nickname the person had, or null for none.</param>
public sealed record FormerPlayer(string? Nickname);
