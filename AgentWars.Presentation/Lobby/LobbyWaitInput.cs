namespace AgentWars.Presentation.Lobby;

/// <summary>One fact that holds the start of a match back, as the host sent it.</summary>
/// <remarks>
/// <para>Purpose: Input of <see cref="LobbyWaiting"/>. The host sends a reason code with a seat and a name, and this project words it.</para>
/// <para>When to use: Built field for field from a host message by the client's adapter, and by hand in a test.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The reason.</param>
/// <param name="Seat">The seat it is about, or 0 when it is about the match.</param>
/// <param name="Name">The name of the player it is about, or null.</param>
public sealed record LobbyWaitInput(WaitingKind Kind, int Seat, string? Name);
