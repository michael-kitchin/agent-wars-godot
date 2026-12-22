namespace AgentWars.Host.Protocol;

/// <summary>Tells the host that the player has watched the playback of the last turn.</summary>
/// <remarks>
/// <para>Purpose: The turn clock starts when every connected player has seen what happened, so a long playback does not eat into the planning time.</para>
/// <para>When to use: When the playback of the turn before the named one ended, or at once when there is none or when the client plays none back.</para>
/// <para>Expected outcome: No answer. The host ignores it when no turn timer runs, from a client without a seat, and for a turn that is not the current one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn that is open for planning.</param>
public sealed record PlaybackFinishedRequest(int TurnNumber) : ClientMessage;
