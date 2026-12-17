using AgentWars.Core.Statistics;

namespace AgentWars.Presentation.Charts;

/// <summary>The side statistics that this client holds.</summary>
/// <remarks>
/// <para>Purpose: Merges the host's statistics updates, so the charts always read one history. Updates merge by key, so their order does not matter, and a restart empties the store first.</para>
/// <para>When to use: One for the client's match. The play screen applies each update that arrives.</para>
/// <para>Expected outcome: An immutable value, replaced by each update.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record StatisticsRecord
{
    /// <summary>The store of a client that has had no update.</summary>
    /// <remarks>
    /// <para>Purpose: The start of every match.</para>
    /// <para>When to use: As the first store of a match.</para>
    /// <para>Expected outcome: An empty history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StatisticsRecord Empty { get; } = new();

    /// <summary>The records that the client holds.</summary>
    /// <remarks>
    /// <para>Purpose: What the charts read.</para>
    /// <para>When to use: Read by <see cref="ChartsSnapshotBuilder"/>.</para>
    /// <para>Expected outcome: A sorted history of the sides the client may see.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public StatisticsHistory History { get; init; } = StatisticsHistory.Empty;

    /// <summary>Applies one update.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the store current.</para>
    /// <para>When to use: When a statistics update arrives.</para>
    /// <para>Expected outcome: The store with the part merged in, or with only the part after a restart.</para>
    /// <para>Exceptions: An argument null exception when the part is missing.</para>
    /// </remarks>
    /// <param name="isRestart">Whether the part starts a whole history.</param>
    /// <param name="part">The records of the update.</param>
    /// <returns>The new store.</returns>
    public StatisticsRecord Apply(bool isRestart, StatisticsHistory part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return new StatisticsRecord { History = (isRestart ? StatisticsHistory.Empty : History).Merge(part) };
    }
}
