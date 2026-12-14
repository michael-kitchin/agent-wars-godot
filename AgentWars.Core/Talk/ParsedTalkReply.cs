using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Talk;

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
