using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config key of the last turn reports.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>last_turn_reports</c>, JSON of seat to its <see cref="TurnReport"/>, for the seats that have one.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: Each seat's <see cref="MatchSeat.LastTurn"/> comes back.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for unreadable JSON.</para>
/// </remarks>
internal sealed class TurnReportConfig : IConfigGroup
{
    /// <summary>The key of the last turn reports.</summary>
    /// <remarks>
    /// <para>Purpose: The reference has no column for them.</para>
    /// <para>When to use: When writing and reading.</para>
    /// <para>Expected outcome: A frozen name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Key = "last_turn_reports";

    /// <summary>Lists the key of the reports.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the reports by seat, with sorted keys.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: One key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var reports = new SortedDictionary<string, TurnReport>(StringComparer.Ordinal);
        foreach (MatchSeat seat in state.Seats.Where(seat => seat.LastTurn is not null))
        {
            reports[StoredText.Of(seat.Id)] = seat.LastTurn!;
        }

        yield return new(Key, StoredJson.Write(reports));
    }

    /// <summary>Reads the reports into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds <see cref="MatchSeat.LastTurn"/>.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its reports. A missing key means none.</para>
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

        foreach ((string seat, TurnReport report) in StoredJson.Read<Dictionary<string, TurnReport>>(json))
        {
            state = state.WithSeat(StoredText.ParseSeat(seat), own => own with { LastTurn = report });
        }

        return state;
    }
}
