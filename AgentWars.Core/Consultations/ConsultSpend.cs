using System.Collections.Immutable;

namespace AgentWars.Core.Consultations;

/// <summary>What a model run used.</summary>
/// <remarks>
/// <para>Purpose: Keeps the counts of a run: calls, tokens, cost, tools and the orders it ended with.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: Numbers only. No text of the model's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Calls">The calls that were sent.</param>
/// <param name="Attempts">The attempts the client made, which is at least the calls.</param>
/// <param name="TokensIn">The prompt tokens.</param>
/// <param name="TokensOut">The completion tokens.</param>
/// <param name="TokensCached">The cached tokens.</param>
/// <param name="Cost">The cost in US dollars.</param>
/// <param name="ToolCounts">How often each tool group was used.</param>
/// <param name="OrdersByKind">How many orders of each kind the run ended with.</param>
public sealed record ConsultSpend(int Calls, int Attempts, int TokensIn, int TokensOut, int TokensCached, double Cost, ImmutableDictionary<string, int> ToolCounts, ImmutableDictionary<string, int> OrdersByKind);
