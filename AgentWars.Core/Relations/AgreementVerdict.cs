using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Relations;

/// <summary>The decision of an agreement's keeper to keep it or to break it, in one turn.</summary>
/// <remarks>
/// <para>Purpose: Lets a chart mark the turns in which a commander chose to keep or break an agreement.</para>
/// <para>When to use: Recorded by <see cref="RelationsRecorder"/> for each turn in which a decision was made.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The agreement's number.</param>
/// <param name="TurnNumber">The turn of the decision.</param>
/// <param name="Decision">Keep or break.</param>
/// <param name="Reason">The reason the commander gave.</param>
public sealed record AgreementVerdict(int Id, int TurnNumber, AgreementDecision Decision, string Reason);
