using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Production;

/// <summary>The edits that a seat can make to the build queue of a hex.</summary>
/// <remarks>
/// <para>Purpose: Sets a whole queue and switches keep building. The reference has add, remove, reorder and count edits with row IDs, and an edit that sends the whole list reaches the same queues without IDs.</para>
/// <para>When to use: When a seat edits a queue in the planning phase.</para>
/// <para>Expected outcome: A new state or a refusal text. A refused edit changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildQueueEdits
{
    /// <summary>Sets the whole queue of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's queue template: counts are limited to 1 to 99, equal neighbors stay apart, entries that cannot be built are skipped and reported while the others still apply, and ships that are already queued at a seaport without sea access stay where the first refused ship was. Stored points stay. When keep building is on, an empty queue turns it off and any other queue makes its last entry the kept item.</para>
    /// <para>When to use: When a seat edits the queue of a hex it controls during planning.</para>
    /// <para>Expected outcome: The changed state and the skipped entries, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="entries">The new queue in build order.</param>
    /// <param name="rubble">The tactical cells that are rubble.</param>
    public static BuildQueueEditResult SetQueue(GameMap map, MatchState state, SeatId seat, HexCell hex, ImmutableArray<QueueEntry> entries, IReadOnlySet<HexCell> rubble)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(rubble);
        GameLog.Debug("Setting the queue of {0} for {1} with {2} entries", hex, seat, entries.IsDefault ? 0 : entries.Length);
        if (Refuse(map, state, seat, hex) is { } refusal)
        {
            return BuildQueueEditResult.Refused(state, refusal);
        }

        ImmutableArray<QueueEntry> wanted = entries.IsDefault ? [] : entries;
        ImmutableArray<QueueItem> available = BuildRules.AvailableItems(map, state, hex, rubble);
        if (available.IsEmpty && !wanted.IsEmpty)
        {
            return BuildQueueEditResult.Refused(state, BuildQueueMessages.NoProduction);
        }

        HexProduction current = state.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null);
        bool navalBlocked = BuildRules.NavalBlockedBySeaAccess(map, state, hex);
        ImmutableArray<QueueEntry> keptShips = navalBlocked ? [.. current.Queue.Where(entry => entry.Item == QueueItem.Naval)] : [];
        ImmutableArray<QueueEntry>.Builder queue = ImmutableArray.CreateBuilder<QueueEntry>();
        ImmutableArray<SkippedEntry>.Builder skipped = ImmutableArray.CreateBuilder<SkippedEntry>();
        bool shipsPlaced = false;
        foreach (QueueEntry entry in wanted)
        {
            int count = Math.Clamp(entry.Count, BuildRules.MinEntryCount, BuildRules.MaxEntryCount);
            if (available.Contains(entry.Item))
            {
                queue.Add(new QueueEntry(entry.Item, count));
                continue;
            }

            string reason = BuildQueueMessages.Unavailable(entry.Item, navalBlocked);
            skipped.Add(new SkippedEntry(entry.Item, reason));
            if (string.Equals(reason, BuildQueueMessages.NoSeaAccess, StringComparison.Ordinal) && !shipsPlaced)
            {
                shipsPlaced = true;
                queue.AddRange(keptShips);
            }
        }

        QueueItem? kept = current.KeepBuilding is null ? null : queue.Count == 0 ? null : queue[^1].Item;
        MatchState changed = state.WithProduction(hex, current with { Queue = queue.ToImmutable(), KeepBuilding = kept });
        return new BuildQueueEditResult(changed, null, skipped.ToImmutable());
    }

    /// <summary>Turns keep building on or off for a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Turning it on keeps the item of the last queue entry. With an empty queue it stays on if it already was, and is otherwise refused.</para>
    /// <para>When to use: When a seat switches keep building on a hex it controls during planning.</para>
    /// <para>Expected outcome: The changed state, or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="keepBuilding">Whether keep building is wanted.</param>
    public static BuildQueueEditResult SetKeepBuilding(GameMap map, MatchState state, SeatId seat, HexCell hex, bool keepBuilding)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Setting keep building of {0} for {1} to {2}", hex, seat, keepBuilding);
        if (Refuse(map, state, seat, hex) is { } refusal)
        {
            return BuildQueueEditResult.Refused(state, refusal);
        }

        HexProduction current = state.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null);
        if (!keepBuilding)
        {
            return new BuildQueueEditResult(state.WithProduction(hex, current with { KeepBuilding = null }), null, []);
        }

        if (current.Queue.IsDefaultOrEmpty)
        {
            return current.KeepBuilding is null
                ? BuildQueueEditResult.Refused(state, BuildQueueMessages.KeepNeedsQueue)
                : new BuildQueueEditResult(state, null, []);
        }

        return new BuildQueueEditResult(state.WithProduction(hex, current with { KeepBuilding = current.Queue[^1].Item }), null, []);
    }

    /// <summary>Finds the reason that an edit cannot be made at all.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the hex, the phase and the controller, in the reference's order.</para>
    /// <para>When to use: By both edits.</para>
    /// <para>Expected outcome: A refusal text, or null when the edit may go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The seat that edits.</param>
    /// <param name="hex">The strategic hex.</param>
    private static string? Refuse(GameMap map, MatchState state, SeatId seat, HexCell hex)
    {
        if (!map.Hexes.ContainsKey(hex))
        {
            return BuildQueueMessages.OffMap;
        }

        if (state.Phase != MatchPhase.Planning)
        {
            return BuildQueueMessages.NotPlanning;
        }

        return state.Control.TryGetValue(hex, out Owner controller) && controller == Owner.Of(seat) ? null : BuildQueueMessages.NotController;
    }
}

/// <summary>The result of a queue edit.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state, the refusal if any, and the entries that were skipped.</para>
/// <para>When to use: As the return value of <see cref="BuildQueueEdits"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the edit, or the unchanged state for a refusal.</param>
/// <param name="Refusal">The reason that nothing changed, or null.</param>
/// <param name="Skipped">The entries that could not be built and were left out.</param>
public sealed record BuildQueueEditResult(MatchState State, string? Refusal, ImmutableArray<SkippedEntry> Skipped)
{
    /// <summary>Tells whether the edit was made.</summary>
    /// <remarks>
    /// <para>Purpose: True when no refusal was given.</para>
    /// <para>When to use: By callers.</para>
    /// <para>Expected outcome: True for an edit that changed the state, even when some entries were skipped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Succeeded => Refusal is null;

    /// <summary>Makes a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the state as it was.</para>
    /// <para>When to use: By the edits.</para>
    /// <para>Expected outcome: A result with the text and no skipped entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The unchanged state.</param>
    /// <param name="reason">The refusal text.</param>
    internal static BuildQueueEditResult Refused(MatchState state, string reason) => new(state, reason, []);
}

/// <summary>A queue entry that was left out of an edit.</summary>
/// <remarks>
/// <para>Purpose: Tells the seat which entry was skipped and why.</para>
/// <para>When to use: In <see cref="BuildQueueEditResult"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Item">The item that was refused.</param>
/// <param name="Reason">The reason, in the reference's words.</param>
public readonly record struct SkippedEntry(QueueItem Item, string Reason);
