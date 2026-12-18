using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>Makes the state that a load read ready to be played on.</summary>
/// <remarks>
/// <para>Purpose: Joins the steps that every load takes after it read a state: drop an open battle that does not fit, hand the named seats over, clear battle notes that have no battle, and end the agreements that the stored options do not allow.</para>
/// <para>When to use: By the host when it opens a match file, before the match is played.</para>
/// <para>Expected outcome: A pure function of its arguments. It draws no number and writes no file.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> for a seat that may not be named.</para>
/// </remarks>
public static class LoadedStates
{
    /// <summary>Prepares a loaded state.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the host one call for everything the state needs after a load.</para>
    /// <para>When to use: Once per load.</para>
    /// <para>Expected outcome: A finished match is returned unchanged. Otherwise the state is run through <see cref="BattleSession.RestoreIfConsistent"/>, the named seats are handed over, the battle notes are cleared when no battle is left, and <see cref="AgreementEnforcement.Enforce"/> runs with the options-changed cause.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when a seat is named for a finished match, is named in both lists, or may not be handed over.</para>
    /// </remarks>
    /// <param name="map">The map of the match.</param>
    /// <param name="state">The state that the file holds.</param>
    /// <param name="aiSeats">The seats that go to an AI commander.</param>
    /// <param name="humanSeats">The seats that go back to a person.</param>
    public static MatchState Prepare(GameMap map, MatchState state, ImmutableArray<SeatId> aiSeats, ImmutableArray<SeatId> humanSeats)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ImmutableArray<SeatId> toAi = aiSeats.IsDefault ? [] : aiSeats;
        ImmutableArray<SeatId> toHuman = humanSeats.IsDefault ? [] : humanSeats;
        if (state.Phase == MatchPhase.Ended || state.Result is not null)
        {
            return toAi.Length + toHuman.Length > 0 ? throw new ArgumentException("A finished match keeps its seats.", nameof(aiSeats)) : state;
        }

        if (toAi.Intersect(toHuman).Any())
        {
            throw new ArgumentException("A seat cannot go both to an AI commander and to a person.", nameof(humanSeats));
        }

        MatchState prepared = BattleSession.RestoreIfConsistent(state);
        prepared = prepared.Seats.Where(seat => seat.IsStandIn).Select(seat => seat.Id).Aggregate(prepared, SeatHandover.FromStandIn);
        prepared = toAi.Aggregate(prepared, SeatHandover.ToAi);
        prepared = toHuman.Aggregate(prepared, SeatHandover.ToHuman);
        if (prepared.Battle is null && prepared.Seats.Any(seat => !seat.BattleNotes.IsDefaultOrEmpty))
        {
            prepared = prepared with { Seats = [.. prepared.Seats.Select(seat => seat with { BattleNotes = [] })] };
        }

        return AgreementEnforcement.Enforce(prepared, AgreementEnforcementCause.OptionsChanged, prepared.TurnNumber).State;
    }
}
