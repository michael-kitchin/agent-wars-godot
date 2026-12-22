using System.Collections.Immutable;

namespace AgentWars.Presentation.Forms;

/// <summary>Everything that <see cref="FormColumnLayout.Solve"/> needs to lay out one form.</summary>
/// <remarks>
/// <para>Purpose: Bundles the measured rows, the number of pairs per row, the width on offer and the rules.</para>
/// <para>When to use: The client builds one for each layout pass.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The visible pairs in row order.</param>
/// <param name="PairsPerRow">1 or 2.</param>
/// <param name="Available">The width the form may use, or null when it sizes to its content.</param>
/// <param name="Rules">The gaps and limits.</param>
public sealed record FormInput(ImmutableArray<FormRowSize> Rows, int PairsPerRow, float? Available, FormLayoutRules Rules);
