using AgentWars.Core.Battles;

namespace AgentWars.Core.Consultations;

/// <summary>Where in a match a model run happened.</summary>
/// <remarks>
/// <para>Purpose: Lets an answer that comes late keep its own turn, battle and beat.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: The battle and beat are null and 0 for a strategic run.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The strategic turn.</param>
/// <param name="Battle">The battle, or null.</param>
/// <param name="Beat">The beat, or 0.</param>
public sealed record ConsultPlace(int Turn, BattleId? Battle, int Beat);
