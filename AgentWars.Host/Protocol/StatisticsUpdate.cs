using System.Collections.Immutable;
using AgentWars.Core.Statistics;

namespace AgentWars.Host.Protocol;

/// <summary>The side statistics that a client may see.</summary>
/// <remarks>
/// <para>Purpose: Tells a client the numbers behind the charts, turn by turn. It is a message of its own, because no view holds them and because a client gets only the sides it may see: during a match another human's numbers are never sent, and the whole history arrives again when the match ends.</para>
/// <para>When to use: Sent by the host to every client that holds a seat or observes, after each turn, and as a whole history to a client that has not had one or whose visibility changed.</para>
/// <para>Expected outcome: At most 200 records of both kinds in one update. A record replaces an earlier one with the same key, so the order of updates does not matter. The first part of a whole history has the restart flag. Nothing in it is a prompt, a reply or a message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history: the client empties its store first.</param>
public sealed record StatisticsUpdate(bool IsRestart) : HostMessage
{
    /// <summary>The numbers of the sides.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the line charts.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Records keyed by turn and seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideStatistics> Sides { get; init; } = [];

    /// <summary>The hexes that sides took from each other.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the relationship rows.</para>
    /// <para>When to use: Merged into the client's store.</para>
    /// <para>Expected outcome: Records keyed by turn, taker and loser.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexesTaken> Taken { get; init; } = [];

    /// <summary>Gathers the records of this part.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client merge them into its store.</para>
    /// <para>When to use: When the update is read.</para>
    /// <para>Expected outcome: A history of the two lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The records.</returns>
    public StatisticsHistory Records() => new() { Sides = Sides, Taken = Taken };
}
