using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>One stance that a talk reply sets.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkReplyStance</c> of the reference.</para>
/// <para>When to use: In a parsed talk reply.</para>
/// <para>Expected outcome: The side, the stance, the cleaned reason and the two scores, which are null when not given or not a whole number from 0 to 4.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Toward">The side the stance is toward.</param>
/// <param name="Stance">The stance.</param>
/// <param name="Reason">The cleaned reason, which can be empty.</param>
/// <param name="Trust">The trust score, or null.</param>
/// <param name="Threat">The threat score, or null.</param>
public sealed record TalkStance(SeatId Toward, Stance Stance, string Reason, int? Trust, int? Threat);
