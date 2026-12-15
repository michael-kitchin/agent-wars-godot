using System.Collections.Immutable;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>One row of a hex's build queue as the popup shows it.</summary>
/// <remarks>
/// <para>Purpose: A row's item and count with the items its type list offers.</para>
/// <para>When to use: In <see cref="BuildPopupModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A row whose item the hex can no longer build still lists it, first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The row's place in the queue, from 0.</param>
/// <param name="Item">What the row builds.</param>
/// <param name="Count">How many.</param>
/// <param name="Options">The items the type list offers, in order.</param>
public sealed record BuildRow(int Index, QueueItem Item, int Count, ImmutableArray<QueueItem> Options);
