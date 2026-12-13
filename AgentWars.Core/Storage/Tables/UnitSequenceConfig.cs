using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage.Tables;

/// <summary>The config keys of the unit number sequences.</summary>
/// <remarks>
/// <para>Purpose: Stores <c>unit_id_sequence_{seat}_{unit type}</c> and <c>unit_display_sequence_{seat}_{unit type}</c> for each sequence a seat has.</para>
/// <para>When to use: In <see cref="ConfigGroups.All"/>.</para>
/// <para>Expected outcome: Each seat's <see cref="MatchSeat.Sequences"/> comes back. A sequence with only one key reads the other as zero.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unreadable number.</para>
/// </remarks>
internal sealed class UnitSequenceConfig : IConfigGroup
{
    /// <summary>The start of the keys that hold the last unit number.</summary>
    /// <remarks>
    /// <para>Purpose: A unit ID is never used twice, also after its unit is gone.</para>
    /// <para>When to use: Followed by the seat, an underscore and the unit type.</para>
    /// <para>Expected outcome: A frozen text from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string IdPrefix = "unit_id_sequence_";

    /// <summary>The start of the keys that hold the last display number.</summary>
    /// <remarks>
    /// <para>Purpose: The number in a unit's name is counted apart from its ID.</para>
    /// <para>When to use: Followed by the seat, an underscore and the unit type.</para>
    /// <para>Expected outcome: A frozen text from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string DisplayPrefix = "unit_display_sequence_";

    /// <summary>Lists the keys of the sequences.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the sequences.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: Two keys for each sequence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state to store.</param>
    public IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (MatchSeat seat in state.Seats)
        {
            foreach (KeyValuePair<UnitType, UnitSequence> pair in seat.Sequences)
            {
                string suffix = StoredText.Of(seat.Id) + "_" + StoredText.Of(pair.Key);
                yield return new(IdPrefix + suffix, ConfigValues.Text(pair.Value.LastOrdinal));
                yield return new(DisplayPrefix + suffix, ConfigValues.Text(pair.Value.LastDisplayOrder));
            }
        }
    }

    /// <summary>Reads the sequences into the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the sequences of each seat.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The state with its sequences.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">A stored value cannot be read.</exception>
    /// <param name="values">Every key.</param>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The state built so far.</param>
    public MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (MatchSeat seat in state.Seats)
        {
            var sequences = seat.Sequences.ToBuilder();
            foreach (UnitType type in Enum.GetValues<UnitType>())
            {
                string suffix = StoredText.Of(seat.Id) + "_" + StoredText.Of(type);
                int? ordinal = ConfigValues.OptionalInt(values, IdPrefix + suffix);
                int? display = ConfigValues.OptionalInt(values, DisplayPrefix + suffix);
                if (ordinal is not null || display is not null)
                {
                    sequences[type] = new UnitSequence(ordinal ?? 0, display ?? 0);
                }
            }

            state = state.WithSeat(seat.Id, own => own with { Sequences = sequences.ToImmutable() });
        }

        return state;
    }
}
