namespace AgentWars.Core.Relations;

/// <summary>The units of the counterpart that a keeper destroyed by attack while an agreement was active.</summary>
/// <remarks>
/// <para>Purpose: Marks a breach on a chart. Only the attacks that concern an active agreement are kept, because the rest are statistics.</para>
/// <para>When to use: Recorded by <see cref="RelationsRecorder"/> after a turn resolves.</para>
/// <para>Expected outcome: An immutable value. Ranged fire, air strikes and missiles count, and close combat does not, because it cannot say who began the fight.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The agreement's number.</param>
/// <param name="TurnNumber">The turn of the attacks.</param>
/// <param name="Units">How many units were destroyed.</param>
public sealed record AgreementAttack(int Id, int TurnNumber, int Units);
