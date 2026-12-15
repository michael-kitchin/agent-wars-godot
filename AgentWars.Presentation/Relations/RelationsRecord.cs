using System.Collections.Immutable;
using AgentWars.Core.Relations;

namespace AgentWars.Presentation.Relations;

/// <summary>The client's store of the agreements, stances and postures of the AI commanders.</summary>
/// <remarks>
/// <para>Purpose: Holds what the host sent in `RelationsUpdate` messages, so the charts milestone finds it in the client and needs no further change in the host. It answers what Electron's `AgreementHistory` and `RelationshipReport` hold.</para>
/// <para>When to use: One for a match, replaced by <see cref="Apply"/> each time an update arrives.</para>
/// <para>Expected outcome: An immutable value. A record replaces an earlier one with the same key, so the order of updates does not matter, and a restart empties it first. It holds no written reason of a stance, because none is sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record RelationsRecord
{
    /// <summary>A store with nothing in it.</summary>
    /// <remarks>
    /// <para>Purpose: The start of a match, and of a client that has not been sent anything.</para>
    /// <para>When to use: As the first value of a screen.</para>
    /// <para>Expected outcome: An empty history.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RelationsRecord Empty { get; } = new();

    /// <summary>Every record the client has.</summary>
    /// <remarks>
    /// <para>Purpose: The raw records, for a chart that wants them all.</para>
    /// <para>When to use: Read by the charts.</para>
    /// <para>Expected outcome: The history, sorted by key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationsHistory History { get; init; } = RelationsHistory.Empty;

    /// <summary>Takes an update into the store.</summary>
    /// <remarks>
    /// <para>Purpose: A restart empties the store first, and a record replaces an earlier one with the same key.</para>
    /// <para>When to use: When a `RelationsArrived` update is read.</para>
    /// <para>Expected outcome: The store with the records of the part.</para>
    /// <para>Exceptions: An argument null exception when the part is missing.</para>
    /// </remarks>
    /// <param name="isRestart">True on the first part of a whole history.</param>
    /// <param name="part">The records of this part.</param>
    /// <returns>The new store.</returns>
    public RelationsRecord Apply(bool isRestart, RelationsHistory part)
    {
        ArgumentNullException.ThrowIfNull(part);
        return new RelationsRecord { History = (isRestart ? RelationsHistory.Empty : History).Merge(part) };
    }

    /// <summary>Lists the agreements with their versions, decisions and attacks.</summary>
    /// <remarks>
    /// <para>Purpose: What Electron's `AgreementHistory` holds.</para>
    /// <para>When to use: Read by the agreement strip.</para>
    /// <para>Expected outcome: One entry for each agreement, by id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The agreements.</returns>
    public ImmutableArray<AgreementHistoryEntry> Agreements() =>
    [
        .. History.Agreements.Select(entry => new AgreementHistoryEntry(
            entry,
            [.. History.Versions.Where(version => version.Id == entry.Id)],
            [.. History.Verdicts.Where(verdict => verdict.Id == entry.Id)],
            [.. History.Attacks.Where(attack => attack.Id == entry.Id)])),
    ];

    /// <summary>Lists the stances as they stood at the end of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: What Electron's `RelationshipReport` holds for a turn: for each pair of sides the stance, the trust and the threat. A pair that has no entry for the turn keeps its latest earlier one.</para>
    /// <para>When to use: Read by the relationship graph.</para>
    /// <para>Expected outcome: One entry for each seat and toward, the latest at or before the turn, sorted by seat and toward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <returns>The stances.</returns>
    public ImmutableArray<StanceEntry> StancesAt(int turn) =>
        [.. History.Stances.Where(entry => entry.TurnNumber <= turn).GroupBy(entry => (entry.Seat, entry.Toward)).Select(group => group.MaxBy(entry => entry.TurnNumber)!).OrderBy(entry => entry.Seat.Number).ThenBy(entry => entry.Toward.Number)];

    /// <summary>Lists the postures of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: What Electron's posture strip holds for a turn.</para>
    /// <para>When to use: Read by the posture strip.</para>
    /// <para>Expected outcome: One entry for each AI side that was in the match at the end of the turn, by seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <returns>The postures.</returns>
    public ImmutableArray<PostureEntry> PosturesAt(int turn) => [.. History.Postures.Where(entry => entry.TurnNumber == turn).OrderBy(entry => entry.Seat.Number)];
}
