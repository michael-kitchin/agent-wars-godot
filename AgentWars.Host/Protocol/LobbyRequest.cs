namespace AgentWars.Host.Protocol;

/// <summary>A request that only the lobby answers.</summary>
/// <remarks>
/// <para>Purpose: Lets a running match refuse every lobby request with one pattern, so that none reaches a rule it does not understand.</para>
/// <para>When to use: As the base of every lobby request.</para>
/// <para>Expected outcome: A match answers it with a rejection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record LobbyRequest : ClientMessage;
