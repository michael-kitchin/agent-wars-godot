namespace AgentWars.Core.Battles;

/// <summary>What happened in the last beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalBeatActivity</c>. The quiet streak and the next beat's prompt read it.</para>
/// <para>When to use: In <see cref="Battle.LastBeatActivity"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="BeatNumber">The beat that this describes.</param>
/// <param name="LeadShots">The shots of the lead party.</param>
/// <param name="OpposingShots">The shots of the opposing party.</param>
/// <param name="MeleeFought">Whether melee was fought.</param>
public readonly record struct BeatActivity(int BeatNumber, int LeadShots, int OpposingShots, bool MeleeFought);
