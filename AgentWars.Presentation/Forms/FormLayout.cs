using System.Collections.Immutable;

namespace AgentWars.Presentation.Forms;

/// <summary>The solved columns and rows of a form.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="FormColumnLayout.Solve"/>.</para>
/// <para>When to use: The container places its children from it.</para>
/// <para>Expected outcome: An immutable value, with one place for each input row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Pairs">One column set for each pair position.</param>
/// <param name="Rows">One place for each input row, in order.</param>
/// <param name="Width">The form's width.</param>
public sealed record FormLayout(ImmutableArray<FormPairColumn> Pairs, ImmutableArray<FormRowPlace> Rows, float Width);
