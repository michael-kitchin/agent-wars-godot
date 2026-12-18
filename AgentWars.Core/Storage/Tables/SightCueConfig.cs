using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>Stores the sight cue option and the units that each AI seat saw at the last planning.</summary>
/// <remarks>
/// <para>Purpose: Keeps <c>sight_cues</c> (<c>1</c> or <c>0</c>) and <c>sight_cue_seen_units</c> (a JSON object of seat to unit ids), as the reference's match file does.</para>
/// <para>When to use: By the match tables, with the other config groups.</para>
/// <para>Expected outcome: A missing <c>sight_cues</c> row reads as off, as in the reference, and a missing or damaged memory row as empty. A match file that was written by this port always has both.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a seat or unit id that cannot be read.</para>
/// </remarks>
internal sealed class SightCueConfig : IConfigGroup
{
    /// <summary>The key of the option.</summary>
    private const string OptionKey = "sight_cues";

    /// <summary>The key of the units that each seat has seen.</summary>
    private const string MemoryKey = "sight_cue_seen_units";

    /// <inheritdoc />
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        yield return new(OptionKey, ConfigValues.Text(state.Settings.SightCues));
        var memory = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
        foreach ((SeatId seat, ImmutableSortedSet<UnitId> units) in state.SightCueMemory)
        {
            memory[StoredText.Of(seat)] = [.. units.Select(unit => unit.ToString()).Order(StringComparer.Ordinal)];
        }

        yield return new(MemoryKey, StoredJson.Write(memory));
    }

    /// <inheritdoc />
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(state);
        bool on = values.TryGetValue(OptionKey, out string? flag) && string.Equals(flag, "1", StringComparison.Ordinal);
        state = state with { Settings = state.Settings with { SightCues = on } };
        if (!values.TryGetValue(MemoryKey, out string? json))
        {
            return state;
        }

        ImmutableSortedDictionary<SeatId, ImmutableSortedSet<UnitId>>.Builder memory = ImmutableSortedDictionary.CreateBuilder<SeatId, ImmutableSortedSet<UnitId>>();
        foreach ((string seatText, string[] units) in StoredJson.Read<Dictionary<string, string[]>>(json))
        {
            memory[StoredText.ParseSeat(seatText)] = [.. units.Select(StoredText.ParseUnit)];
        }

        return state with { SightCueMemory = memory.ToImmutable() };
    }
}
