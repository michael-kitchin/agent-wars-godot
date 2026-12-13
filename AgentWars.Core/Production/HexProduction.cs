using System.Collections.Immutable;

namespace AgentWars.Core.Production;

/// <summary>What one hex has in production.</summary>
/// <remarks>
/// <para>Purpose: Holds the build queue, the points stored from earlier turns and the item that the hex keeps building when its queue is empty.</para>
/// <para>When to use: In the match state, for each hex that has any of the three.</para>
/// <para>Expected outcome: An immutable value. A hex with nothing to remember has no entry at all.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Queue">The entries in the order they are built.</param>
/// <param name="StoredPoints">The production points that were kept from earlier turns.</param>
/// <param name="KeepBuilding">The item that the hex builds again when its queue is empty, or null.</param>
public sealed record HexProduction(ImmutableArray<QueueEntry> Queue, int StoredPoints, QueueItem? KeepBuilding)
{
    /// <summary>Tells whether the hex has nothing to remember.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the match state drop the entry of a hex that has no queue, no stored points and no item to keep building.</para>
    /// <para>When to use: By the match state when it stores a hex.</para>
    /// <para>Expected outcome: True when the queue is empty, no points are stored and no item is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Queue.IsDefaultOrEmpty && StoredPoints == 0 && KeepBuilding is null;
}
