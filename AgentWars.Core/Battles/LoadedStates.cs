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
    /// <para>Expected outcome: A finished match is returned unchanged. Otherwise the state is run through <see cref="BattleSession.RestoreIfConsistent"/>, the stored plans and consultation basis of every seat that changes hands are dropped, a stand-in's seat goes back to its player, the named seats are handed over, the battle notes are cleared when no battle is left, and <see cref="AgreementEnforcement.Enforce"/> runs with the options-changed cause.</para>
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

        ImmutableArray<SeatId> standIns = [.. state.Seats.Where(seat => seat.IsStandIn).Select(seat => seat.Id)];
        ImmutableArray<SeatId> changing = [.. toAi, .. toHuman, .. standIns];
        MatchState prepared = KeepTurnPlans(state, BattleSession.RestoreIfConsistent(state), changing);
        prepared = KeepConsultBasis(prepared, changing);
        prepared = standIns.Aggregate(prepared, SeatHandover.FromStandIn);
        prepared = toAi.Aggregate(prepared, SeatHandover.ToAi);
        prepared = toHuman.Aggregate(prepared, SeatHandover.ToHuman);
        if (prepared.Battle is null && prepared.Seats.Any(seat => !seat.BattleNotes.IsDefaultOrEmpty))
        {
            prepared = prepared with { Seats = [.. prepared.Seats.Select(seat => seat with { BattleNotes = [] })] };
        }

        return AgreementEnforcement.Enforce(prepared, AgreementEnforcementCause.OptionsChanged, prepared.TurnNumber).State;
    }

    /// <summary>Keeps the stored plans of the open turn that a load may still use.</summary>
    /// <remarks>
    /// <para>Purpose: A plan counts only for the turn it was made in, in a state whose battle is still open, and for a seat that stays an active AI seat. Any other plan is dropped, and its seat is asked again.</para>
    /// <para>When to use: By <see cref="Prepare"/>, before seats change hands.</para>
    /// <para>Expected outcome: The state with its plans cut down, or with none when the turn differs or the battle could not be restored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="original">The state as stored.</param>
    /// <param name="restored">The state after its battle was checked.</param>
    /// <param name="changing">The seats that change hands.</param>
    private static MatchState KeepTurnPlans(MatchState original, MatchState restored, ImmutableArray<SeatId> changing)
    {
        if (restored.TurnPlans is not { } plans)
        {
            return restored;
        }

        bool battleDropped = original.Battle is not null && restored.Battle is null;
        if (plans.Turn != restored.TurnNumber || battleDropped)
        {
            return restored with { TurnPlans = null };
        }

        ImmutableArray<SeatTurnPlan> kept = [.. plans.Seats.Where(entry => !changing.Contains(entry.Seat) && restored.Seats.Any(seat => seat.Id == entry.Seat && seat.Kind == SeatKind.Ai && seat.IsActive))];
        return restored with { TurnPlans = plans with { Seats = kept } };
    }

    /// <summary>Cuts what decides whom a load asks down to what still holds.</summary>
    /// <remarks>
    /// <para>Purpose: The facts count only for the turn they were kept for, and the verdict on a battle's beat only for that beat of an open battle. A seat that changes hands is dropped from both, so that it is asked.</para>
    /// <para>When to use: By <see cref="Prepare"/>, before seats change hands.</para>
    /// <para>Expected outcome: The state with its basis cut down, or with none when nothing is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after its battle was checked.</param>
    /// <param name="changing">The seats that change hands.</param>
    private static MatchState KeepConsultBasis(MatchState state, ImmutableArray<SeatId> changing)
    {
        if (state.ConsultBasis is not { } basis)
        {
            return state;
        }

        if (basis.Turn != state.TurnNumber)
        {
            return state with { ConsultBasis = null };
        }

        BattleSkips? battle = basis.Battle is { } skips && state.Battle is { } open && open.Id.Value == skips.Battle && open.Beat == skips.Beat
            ? skips with { Skipped = [.. skips.Skipped.Where(seat => !changing.Contains(seat))] }
            : null;
        ConsultBasis kept = basis with { Seats = [.. basis.Seats.Where(entry => !changing.Contains(entry.Seat))], Battle = battle };
        return state with { ConsultBasis = kept.IsEmpty ? null : kept };
    }
}
