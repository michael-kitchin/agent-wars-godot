namespace AgentWars.Host.Protocol;

/// <summary>Takes Ready back and withdraws the seat's orders.</summary>
/// <remarks>
/// <para>Purpose: Lets a player change their mind until the turn resolves.</para>
/// <para>When to use: After a ready request, before the turn resolves.</para>
/// <para>Expected outcome: A new view showing the seat as Planning, or a rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn whose orders are withdrawn.</param>
public sealed record UnreadyRequest(int TurnNumber) : ClientMessage;
