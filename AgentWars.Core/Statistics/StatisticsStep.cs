using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Statistics;

/// <summary>What the recorder needs to record one resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Keeps the recorder's call short and names each state.</para>
/// <para>When to use: By the host after a turn resolves.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Previous">The state of the last statistics record, or null when it is not known.</param>
/// <param name="Turn">The turn that the new record describes.</param>
/// <param name="After">The state after the resolution.</param>
/// <param name="SpentMissiles">The missiles that were launched in the turn, which are no loss.</param>
/// <param name="CostOf">Gives the model cost of a seat in US dollars.</param>
public sealed record StatisticsStep(MatchState? Previous, int Turn, MatchState After, IReadOnlySet<UnitId> SpentMissiles, Func<SeatId, double> CostOf);
