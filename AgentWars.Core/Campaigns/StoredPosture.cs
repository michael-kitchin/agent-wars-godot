namespace AgentWars.Core.Campaigns;

/// <summary>A posture and the turn it was stored.</summary>
/// <remarks>
/// <para>Purpose: The commander may change its posture only after a fixed number of turns.</para>
/// <para>When to use: By the reply check, the briefing and the match file.</para>
/// <para>Expected outcome: The posture with the turn that it began.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Posture">The declared posture.</param>
/// <param name="SinceTurn">The turn on which the posture was stored, which starts the hold.</param>
public sealed record StoredPosture(Posture Posture, int SinceTurn);
