using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Reports;

/// <summary>A titled group of report lines.</summary>
/// <remarks>
/// <para>Purpose: One side's losses and changes, or the Updates.</para>
/// <para>When to use: In <see cref="ReportText"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The title, such as "Your Losses".</param>
/// <param name="Owner">The side the section belongs to, or null for Updates.</param>
/// <param name="Lines">The lines.</param>
public sealed record ReportSection(string Title, Owner? Owner, ImmutableArray<ReportLine> Lines);
