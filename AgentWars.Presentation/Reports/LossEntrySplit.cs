using System.Collections.Immutable;

namespace AgentWars.Presentation.Reports;

/// <summary>The units that stay named and the types that collapse, for one line.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>LossEntrySplit</c>, so a caller that paints flags can see the units and not only the joined sentence.</para>
/// <para>When to use: Built by <see cref="LossEntries.Split"/>.</para>
/// <para>Expected outcome: Named units in input order, and groups in <see cref="LossEntries.GroupOrder"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Named">The units that stay named.</param>
/// <param name="Groups">The types that collapsed.</param>
public sealed record LossEntrySplit(ImmutableArray<LossUnit> Named, ImmutableArray<LossGroup> Groups);
