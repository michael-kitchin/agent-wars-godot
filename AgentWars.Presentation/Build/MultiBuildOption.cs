using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>One choice in a type list of the multi-hex popup.</summary>
/// <remarks>
/// <para>Purpose: An item with its label, which says how many of the selected hexes can build it.</para>
/// <para>When to use: In <see cref="MultiBuildRow.Options"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Item">The item.</param>
/// <param name="Label">The label, such as "Armor (all hexes)" or "Naval (2 hexes)".</param>
public sealed record MultiBuildOption(QueueItem Item, string Label);
