using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>One message that a talk reply sends.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkReplyMessage</c> of the reference.</para>
/// <para>When to use: In a parsed talk reply.</para>
/// <para>Expected outcome: The recipient and the cleaned text, which is never empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="To">The recipient.</param>
/// <param name="Text">The cleaned text.</param>
public sealed record TalkMessage(SeatId To, string Text);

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

/// <summary>What a commander said and decided in a talk.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ParsedTalkReply</c> of the reference.</para>
/// <para>When to use: As the content of a talk that was read.</para>
/// <para>Expected outcome: At most one message and one stance for each side, the agreements that were usable, and the number of entries that were dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Messages">The messages.</param>
/// <param name="Stances">The stances.</param>
/// <param name="Agreements">The agreements that were offered.</param>
/// <param name="DroppedCount">How many entries were dropped.</param>
public sealed record ParsedTalkReply(ImmutableArray<TalkMessage> Messages, ImmutableArray<TalkStance> Stances, ImmutableArray<OfferedAgreement> Agreements, int DroppedCount);
