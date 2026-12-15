using System.Collections.Immutable;

namespace AgentWars.Presentation.Commanders;

/// <summary>The reasoning list for one model.</summary>
/// <remarks>
/// <para>Purpose: The items, the one that is selected and whether the list can be used.</para>
/// <para>When to use: Returned by <see cref="ModelChoices.Efforts"/>.</para>
/// <para>Expected outcome: An immutable value. The list is disabled when the model offers fewer than two levels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Items">The items in order.</param>
/// <param name="Selected">The value that is selected.</param>
/// <param name="Enabled">Whether the player can change it.</param>
public sealed record EffortChoices(ImmutableArray<EffortChoice> Items, string Selected, bool Enabled);
