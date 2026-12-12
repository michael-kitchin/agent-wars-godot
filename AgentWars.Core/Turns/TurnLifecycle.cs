using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Turns;

/// <summary>Moves a match through its phases.</summary>
/// <remarks>
/// <para>Purpose: The only code that changes the phase, the turn number or the result of a match after it is created. Resolution is not written yet: movement, combat, production and hiring will run between <see cref="BeginResolution"/> and <see cref="FinishTurn"/>, and this type only closes a turn. The host session has phases of its own for the stub game and will use this type when it plays real matches.</para>
/// <para>When to use: By the host.</para>
/// <para>Expected outcome: New states, and an exception for a change from the wrong phase.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnLifecycle
{
    /// <summary>Starts the resolution of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the match from planning to resolving.</para>
    /// <para>When to use: When all seats have given their orders.</para>
    /// <para>Expected outcome: The new state.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The match is not in the planning phase.</exception>
    /// <param name="state">The match.</param>
    public static MatchState BeginResolution(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Beginning the resolution of turn {0}", state.TurnNumber);
        RequirePhase(state, MatchPhase.Planning);
        return state with { Phase = MatchPhase.Resolving };
    }

    /// <summary>Closes a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the outcome for the current turn, stores each knockout and place and the result, applies the consequences of each knockout in seat order, and then adds 1 to the turn number. The number goes up even when the match has ended, as in the reference.</para>
    /// <para>When to use: When resolution is done.</para>
    /// <para>Expected outcome: Planning on the next turn, or Ended.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The map is not the match's.</exception>
    /// <exception cref="InvalidOperationException">The match is not in the resolving phase.</exception>
    /// <param name="state">The match.</param>
    /// <param name="map">The map that the match is played on.</param>
    public static MatchState FinishTurn(MatchState state, GameMap map)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(map);
        GameLog.Debug("Finishing turn {0}", state.TurnNumber);
        if (!string.Equals(map.Profile.Id, state.MapId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"The map '{map.Profile.Id}' is not the match's map '{state.MapId}'.", nameof(map));
        }

        RequirePhase(state, MatchPhase.Resolving);
        EndOfTurnOutcome outcome = EndOfTurnRules.Decide(MatchOutcomeFacts.Build(state, map));
        ImmutableArray<MatchSeat> seats = [.. state.Seats.Select(seat => Stored(seat, outcome, state.TurnNumber))];
        MatchState written = state with { Seats = seats, Result = outcome.Result };
        foreach (KnockoutDecision knockout in outcome.Knockouts)
        {
            written = KnockoutConsequences.Apply(written, knockout.Seat);
        }

        return written with { Phase = outcome.Result is null ? MatchPhase.Planning : MatchPhase.Ended, TurnNumber = state.TurnNumber + 1 };
    }

    /// <summary>Ends a match at the request of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks the active seats by city hexes and knocks nobody out. The turn number stays. The reason keeps the reference's name, ended by human, although the host seat ends the match.</para>
    /// <para>When to use: When the host stops a match during planning.</para>
    /// <para>Expected outcome: Ended, with a winner only when one seat is alone in first place.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The match is not in the planning phase.</exception>
    /// <param name="state">The match.</param>
    public static MatchState EndByHost(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("The host ends the match on turn {0}", state.TurnNumber);
        RequirePhase(state, MatchPhase.Planning);
        SeatId[] active = [.. state.Seats.Where(seat => seat.IsActive).Select(seat => seat.Id)];
        ImmutableArray<SeatPlace> places = CityHexes.Rank(active, CityHexes.Count(state.Control, state.Infrastructure));
        ImmutableArray<MatchSeat> seats = [.. state.Seats.Select(seat => places.FirstOrDefault(place => place.Seat == seat.Id) is { } found ? seat with { Place = found.Place } : seat)];
        return state with
        {
            Seats = seats,
            Phase = MatchPhase.Ended,
            Result = new MatchResult(GameEndReason.EndedByHuman, EndOfTurnRules.SoleFirst(places)),
        };
    }

    /// <summary>Stores the outcome on one seat.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat gets its turn, credit, reasons and place. A ranked seat gets its place.</para>
    /// <para>When to use: By <see cref="FinishTurn"/>.</para>
    /// <para>Expected outcome: The seat, changed or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="outcome">The outcome of the turn.</param>
    /// <param name="turn">The turn that has just finished.</param>
    private static MatchSeat Stored(MatchSeat seat, EndOfTurnOutcome outcome, int turn)
    {
        KnockoutDecision? knockout = outcome.Knockouts.FirstOrDefault(row => row.Seat == seat.Id);
        if (knockout is not null)
        {
            return seat with { Knockout = new SeatKnockout(turn, knockout.By, knockout.Reasons), Place = knockout.Place };
        }

        SeatPlace? ranked = outcome.FinalPlaces.FirstOrDefault(row => row.Seat == seat.Id);
        return ranked is null ? seat : seat with { Place = ranked.Place };
    }

    /// <summary>Checks the phase.</summary>
    /// <remarks>
    /// <para>Purpose: Throws when the match is in another phase.</para>
    /// <para>When to use: By each change.</para>
    /// <para>Expected outcome: Nothing.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">The match is in another phase.</exception>
    /// <param name="state">The match.</param>
    /// <param name="phase">The phase that the change needs.</param>
    private static void RequirePhase(MatchState state, MatchPhase phase)
    {
        if (state.Phase != phase)
        {
            throw new InvalidOperationException($"The match is in the {state.Phase} phase, not the {phase} phase.");
        }
    }
}
