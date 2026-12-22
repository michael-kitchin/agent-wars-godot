namespace AgentWars.Presentation.Replay;

/// <summary>Holds the facts that decide whether the replay of the port's own match may be turned on.</summary>
/// <remarks>
/// <para>Purpose: The client copies what it knows into this record, and <see cref="ReplayAvailability"/> decides.</para>
/// <para>When to use: Each time the game menu opens or the P key is pressed.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="InBattle">Whether a tactical battle is open.</param>
/// <param name="Resolving">Whether Ready or a beat is in flight or its playback runs.</param>
/// <param name="GuestAfterEnd">Whether this player is a guest of a match between computers and the match has ended.</param>
/// <param name="ReplayOn">Whether the replay is on.</param>
public sealed record ReplayInput(bool InBattle, bool Resolving, bool GuestAfterEnd, bool ReplayOn);
