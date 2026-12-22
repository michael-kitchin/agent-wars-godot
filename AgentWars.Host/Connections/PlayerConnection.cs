namespace AgentWars.Host.Connections;

/// <summary>One connection of one player, as the register counts it.</summary>
/// <remarks>
/// <para>Purpose: Names the connection, so that the end of an old connection cannot mark a player away after a newer one replaced it.</para>
/// <para>When to use: Returned when a player is added or rejoins, and given back to <see cref="PlayerRegister.Disconnect"/>.</para>
/// <para>Expected outcome: Never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="PlayerId">The player's ID.</param>
/// <param name="ConnectionId">A number that is never used twice in a run.</param>
public readonly record struct PlayerConnection(string PlayerId, long ConnectionId);
