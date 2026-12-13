using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config key of the paused build queues.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>queue_paused_hexes</c>, JSON of seat to the hexes whose queue is paused.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: Each seat's <see cref="MatchSeat.PausedQueues"/> comes back.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON.</para>
/// </remarks>
internal sealed class QueuePauseConfig : IConfigGroup
{
    /// <summary>The key of the paused queues.</summary>
    /// <remarks>
    /// <para>Purpose: The same key as in the reference.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "queue_paused_hexes";

    /// <summary>Lists the key of the paused queues.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the paused hexes of the seats that have any, with sorted keys.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: One key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var paused = new SortedDictionary<string, ImmutableSortedSet<HexCell>>(StringComparer.Ordinal);
        foreach (MatchSeat seat in state.Seats.Where(seat => seat.PausedQueues.Count > 0))
        {
            paused[StoredText.Of(seat.Id)] = seat.PausedQueues;
        }

        yield return new(Key, StoredJson.Write(paused));
    }

    /// <summary>Reads the paused queues into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds each seat's paused hexes.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its paused queues. A missing key means none.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!values.TryGetValue(Key, out string? json))
        {
            return state;
        }

        foreach ((string seatText, ImmutableSortedSet<HexCell> hexes) in StoredJson.Read<Dictionary<string, ImmutableSortedSet<HexCell>>>(json))
        {
            state = state.WithSeat(StoredText.ParseSeat(seatText), own => own with { PausedQueues = hexes });
        }

        return state;
    }
}
