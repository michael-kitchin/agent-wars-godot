using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>What recording the entries of one reply did.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>PersistTalkAgreementsResult</c> with the new state and the changes.</para>
/// <para>When to use: From <see cref="AgreementRecording.Record"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match after the entries.</param>
/// <param name="StoredCount">How many entries were stored or applied.</param>
/// <param name="DroppedCount">How many entries were dropped.</param>
/// <param name="NotRecorded">The entries the limits refused, for the commander's note.</param>
/// <param name="Recorded">The changes, in the order they were made.</param>
public sealed record AgreementRecordResult(MatchState State, int StoredCount, int DroppedCount, ImmutableArray<NotRecordedAgreement> NotRecorded, ImmutableArray<AgreementRecorded> Recorded);
