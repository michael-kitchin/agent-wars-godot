using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Statistics;

/// <summary>The side statistics of a match, turn by turn.</summary>
/// <remarks>
/// <para>Purpose: The match keeps only the latest state, but the charts draw every turn, so the host keeps what each turn held. It sits beside the relations history. A turn's hexes taken are known when that turn's side records have <see cref="SideStatistics.UnitsLost"/> set, because the recorder fills both from the same comparison.</para>
/// <para>When to use: Held in <see cref="MatchState.Statistics"/>, changed only by <see cref="StatisticsRecorder"/>, and written to the match file.</para>
/// <para>Expected outcome: Every list is sorted by its key, and a record with the same key replaces the old one, so recording the same step twice changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record StatisticsHistory
{
    /// <summary>The history of a match that has recorded nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a new match its start.</para>
    /// <para>When to use: As the default of the match state.</para>
    /// <para>Expected outcome: Two empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static StatisticsHistory Empty { get; } = new();

    /// <summary>Each side's numbers at each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the line charts.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by turn, then seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideStatistics> Sides { get; init; } = [];

    /// <summary>The hexes that sides took from each other.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the relationship rows.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: Sorted by turn, then taker, then loser.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexesTaken> Taken { get; init; } = [];

    /// <summary>Counts every record of both kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a feed tell an empty history from one with records.</para>
    /// <para>When to use: By the host and the tests.</para>
    /// <para>Expected outcome: The sum of the two lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => KeyedRecords.Length(Sides) + KeyedRecords.Length(Taken);

    /// <summary>Sorts both lists by their keys.</summary>
    /// <remarks>
    /// <para>Purpose: Puts what a file gave back in the order the recorder keeps.</para>
    /// <para>When to use: After reading the match file.</para>
    /// <para>Expected outcome: The same history, sorted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The sorted history.</returns>
    public StatisticsHistory Sorted() => this with
    {
        Sides = Sides.IsDefault ? [] : [.. Sides.OrderBy(SideKey)],
        Taken = Taken.IsDefault ? [] : [.. Taken.OrderBy(TakenKey)],
    };

    /// <summary>Merges the records of another history into this one.</summary>
    /// <remarks>
    /// <para>Purpose: A record replaces an earlier one with the same key, so the order of updates does not matter. A client builds its store this way.</para>
    /// <para>When to use: When a client reads an update, and when a feed reads what changed.</para>
    /// <para>Expected outcome: A sorted history with every record of both, the part's record where the keys match.</para>
    /// <para>Exceptions: An argument null exception when the part is missing.</para>
    /// </remarks>
    /// <param name="part">The records to add.</param>
    /// <returns>The merged history.</returns>
    public StatisticsHistory Merge(StatisticsHistory part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return new StatisticsHistory
        {
            Sides = KeyedRecords.Union(Sides, part.Sides, SideKey),
            Taken = KeyedRecords.Union(Taken, part.Taken, TakenKey),
        };
    }

    /// <summary>Records a side's numbers, replacing the record of the same turn and seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one record for each side and turn.</para>
    /// <para>When to use: At the match start and after each resolution.</para>
    /// <para>Expected outcome: The history with the record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The record.</param>
    /// <returns>The new history.</returns>
    public StatisticsHistory Put(SideStatistics entry) => this with { Sides = KeyedRecords.Replace(Sides, entry, SideKey) };

    /// <summary>Records a capture, replacing the one of the same turn, taker and loser.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one total for each pair and turn.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The history with the record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The record.</param>
    /// <returns>The new history.</returns>
    public StatisticsHistory Put(HexesTaken entry) => this with { Taken = KeyedRecords.Replace(Taken, entry, TakenKey) };

    /// <summary>The sort key of a side's record.</summary>
    /// <remarks>
    /// <para>Purpose: Orders records by turn and seat.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The record.</param>
    /// <returns>The key.</returns>
    private static (int, int) SideKey(SideStatistics entry) => (entry.TurnNumber, entry.Seat.Number);

    /// <summary>The sort key of a capture.</summary>
    /// <remarks>
    /// <para>Purpose: Orders captures by turn, taker and loser.</para>
    /// <para>When to use: By the lists.</para>
    /// <para>Expected outcome: A tuple.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The record.</param>
    /// <returns>The key.</returns>
    private static (int, int, int) TakenKey(HexesTaken entry) => (entry.TurnNumber, entry.By.Number, entry.From.Number);
}
