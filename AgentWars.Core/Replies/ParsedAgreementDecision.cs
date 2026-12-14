using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Replies;

/// <summary>One decision about an agreement that an orders reply names.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>ParsedAgreementDecision</c> of the reference.</para>
/// <para>When to use: By the reply reader and by the code that applies decisions.</para>
/// <para>Expected outcome: The agreement's number, keep or break, and the reason after cleaning.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AgreementId">The agreement's number.</param>
/// <param name="Decision">Whether the seat keeps or breaks it this turn.</param>
/// <param name="Reason">The reason, which can be empty.</param>
public sealed record ParsedAgreementDecision(int AgreementId, AgreementDecision Decision, string Reason);
