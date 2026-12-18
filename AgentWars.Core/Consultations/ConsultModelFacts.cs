using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>The model settings of a run, without any key.</summary>
/// <remarks>
/// <para>Purpose: Says which model, effort and provider sort a summary belongs to.</para>
/// <para>When to use: In <see cref="ConsultSummary"/>.</para>
/// <para>Expected outcome: Plain settings. No key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ModelId">The model.</param>
/// <param name="Effort">The reasoning effort, or null for the default.</param>
/// <param name="Sort">The provider sort.</param>
public sealed record ConsultModelFacts(string ModelId, string? Effort, ProviderSort Sort);
