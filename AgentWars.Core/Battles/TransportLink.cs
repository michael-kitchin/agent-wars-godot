using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>A land unit assigned to a naval unit that carries it.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalTransportBaselineRow</c>. A battle changes the cargo, and the baseline puts back what the strategic map held when the battle started.</para>
/// <para>When to use: In <see cref="State.MatchState.TransportBaseline"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Land">The carried land unit.</param>
/// <param name="Naval">The carrier.</param>
public readonly record struct TransportLink(UnitId Land, UnitId Naval);
