using System.Collections.Immutable;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>One row of the template queue in the multi-hex popup.</summary>
/// <remarks>
/// <para>Purpose: A row's item and count with the choices its type list offers.</para>
/// <para>When to use: In <see cref="MultiBuildModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value. A row whose item no hex can build still lists it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The row's place in the template, from 0.</param>
/// <param name="Item">What the row builds.</param>
/// <param name="Count">How many on each hex.</param>
/// <param name="Options">The choices, in item order.</param>
public sealed record MultiBuildRow(int Index, QueueItem Item, int Count, ImmutableArray<MultiBuildOption> Options);
