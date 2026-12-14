using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>What storing a round of talks gave.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state and what each seat's talk stored, for the host to report.</para>
/// <para>When to use: As the result of <see cref="TalkResults.Store"/>.</para>
/// <para>Expected outcome: The state, the messages each seat sent by seat number, and the agreement changes each seat made by seat number. A seat that stored nothing has no entry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state with the round stored.</param>
/// <param name="Sent">The messages that were stored, by the sender's seat number.</param>
/// <param name="Recorded">The agreement changes that were stored, by the seat's number.</param>
public sealed record TalkStored(MatchState State, ImmutableSortedDictionary<int, ImmutableArray<SideMessage>> Sent, ImmutableSortedDictionary<int, ImmutableArray<AgreementRecorded>> Recorded);
