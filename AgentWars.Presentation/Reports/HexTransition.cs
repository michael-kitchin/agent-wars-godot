using AgentWars.Core.State;

namespace AgentWars.Presentation.Reports;

/// <summary>One hex that changed hands.</summary>
/// <remarks>
/// <para>Purpose: What the hex sentences count: who held a hex and who holds it now.</para>
/// <para>When to use: As the input of <see cref="HexChangeLines"/>.</para>
/// <para>Expected outcome: An immutable value. A change with no former or no new holder is not counted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The side that held it, or null when unknown.</param>
/// <param name="To">The side that holds it now, or null when unknown.</param>
public sealed record HexTransition(Owner? From, Owner? To);
