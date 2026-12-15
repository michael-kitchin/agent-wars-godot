using System.Collections.Immutable;
using AgentWars.Core.Relations;

namespace AgentWars.Presentation.Relations;

/// <summary>One agreement with everything the history holds of it.</summary>
/// <remarks>
/// <para>Purpose: Gathers an agreement's fixed facts, its versions, its keeper's decisions and the attacks under it, which is what the agreement strip of the charts draws.</para>
/// <para>When to use: Read from <see cref="RelationsRecord.Agreements"/>.</para>
/// <para>Expected outcome: The lists are sorted by turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Entry">The fixed facts.</param>
/// <param name="Versions">The state of the agreement in each turn in which it changed.</param>
/// <param name="Verdicts">The decisions to keep or break it.</param>
/// <param name="Attacks">The units the keeper destroyed by attack while it was active.</param>
public sealed record AgreementHistoryEntry(AgreementEntry Entry, ImmutableArray<AgreementVersion> Versions, ImmutableArray<AgreementVerdict> Verdicts, ImmutableArray<AgreementAttack> Attacks);
