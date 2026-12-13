namespace AgentWars.Core.Production;

/// <summary>One line of a build queue.</summary>
/// <remarks>
/// <para>Purpose: Pairs an item with the number of times it is still to be built.</para>
/// <para>When to use: In the queue of a hex.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Item">What is built.</param>
/// <param name="Count">How many are still to be built, at least 1.</param>
public readonly record struct QueueEntry(QueueItem Item, int Count);
