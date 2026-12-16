using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Consultations;

/// <summary>Decides whether a commander is consulted after a beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>afterTacticalBeatResolution</c> up to the talk round, with <c>evaluateTacticalMandatoryOverrides</c>, <c>buildTacticalBeatResolutionReadyParticipants</c> and the beat's use of <c>computePostResolutionConsultTriggers</c>, and the seats that <c>runEventDrivenAfterTacticalBeatConsultation</c> asks. The reference's strategic overrides name strategic parents and standing orders that a battle has none of, so a battle has only the loss of a sub-unit.</para>
/// <para>When to use: After each beat, for each seat that <see cref="Seats"/> lists. The talk round and the unread-message override come after it, because they read the messages. The restore of the callback stash lives in <see cref="BattleEnd"/>.</para>
/// <para>Expected outcome: A <see cref="BattleConsultDecision"/>. It changes no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleConsults
{
    /// <summary>Lists the seats that are asked after a beat, in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seat list of <c>runEventDrivenAfterTacticalBeatConsultation</c>: the lead and then the opposing party of a battle between two AI seats, or only the AI opposing party of a battle with a human. A battle that ended, one against the neutral garrison and one with no AI seat have none. The reference asks the first active AI seat of the match for a battle between two humans, which it cannot have.</para>
    /// <para>When to use: After a beat, before the seats are asked.</para>
    /// <para>Expected outcome: The seats, lead first.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle after the beat.</param>
    public static ImmutableArray<SeatId> Seats(MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        BattleParties parties = battle.Parties;
        bool twoParty = parties.Shape == BattleShape.TwoParty;
        if ((twoParty && battle.EndReason is not null) || parties.Opposing.Seat is null)
        {
            return [];
        }

        if (twoParty)
        {
            return parties.Lead.Seat is { } lead && IsAi(state, lead) && IsAi(state, parties.Opposing.Seat.Value) ? [lead, parties.Opposing.Seat.Value] : [];
        }

        return IsAi(state, parties.Opposing.Seat.Value) ? [parties.Opposing.Seat.Value] : [];
    }

    /// <summary>Evaluates the beat for one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Walks the reference's skips in its order, then reads the mandatory reasons, the subscriptions and the policy.</para>
    /// <para>When to use: Once for each seat of <see cref="Seats"/> after each beat. <paramref name="led"/> is false for a seat that has no model or no key.</para>
    /// <para>Expected outcome: The decision. For a battle with a human the asked seat is the AI opposing party, whatever <paramref name="requested"/> says.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="requested">The seat that is asked.</param>
    /// <param name="led">Whether a model and a key lead the seat.</param>
    public static BattleConsultDecision Evaluate(MatchState state, Battle battle, BeatPlayback playback, SeatId requested, bool led)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(playback);
        GameLog.Debug("Evaluating beat {0} of battle {1} for {2}", battle.Beat, battle.Id, requested);
        BattleParties parties = battle.Parties;
        bool twoParty = parties.Shape == BattleShape.TwoParty;
        if (twoParty && battle.EndReason is not null)
        {
            return Skipped(BattleConsultStatus.BattleEnded, null);
        }

        if (!led)
        {
            return Skipped(BattleConsultStatus.NoModel, null);
        }

        if (RosterEnded(battle))
        {
            return Skipped(BattleConsultStatus.NoUnits, null);
        }

        if (parties.Opposing.Seat is null)
        {
            return Skipped(BattleConsultStatus.NeutralParty, null);
        }

        SeatId seat = twoParty || !IsAi(state, parties.Opposing.Seat.Value) ? requested : parties.Opposing.Seat.Value;
        if (twoParty && Owner.Of(seat) != parties.Lead && Owner.Of(seat) != parties.Opposing)
        {
            return Skipped(BattleConsultStatus.NotInBattle, seat);
        }

        return Decide(state, battle, playback, seat);
    }

    /// <summary>Consults a seat that has an unread message, whatever the policy said.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's override after the talk round: a commander whom the policy left alone is still consulted when the talk wrote a message that it has not read.</para>
    /// <para>When to use: After the beat's talk round, with the state that holds the talk's messages.</para>
    /// <para>Expected outcome: A decision to consult when the policy said no new consult, messages are on and the seat has an unread message, and the decision unchanged otherwise.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The state after the talk round.</param>
    /// <param name="decision">The policy's decision.</param>
    /// <param name="messages">Whether the commander may read messages.</param>
    public static BattleConsultDecision WithUnreadMessages(MatchState state, BattleConsultDecision decision, bool messages)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(decision);
        if (decision.Status != BattleConsultStatus.NoNewConsult || decision.Seat is not { } seat || !messages || ConsultOpening.UnreadPromptMessages(state, seat) <= 0)
        {
            return decision;
        }

        GameLog.Info("{0} on turn {1}: consulted because a message is unread", seat, state.TurnNumber);
        return decision with { Status = BattleConsultStatus.Consult };
    }

    /// <summary>Reads the events of the beat and the policy for a seat that is asked.</summary>
    /// <remarks>
    /// <para>Purpose: The second half of <c>afterTacticalBeatResolution</c>.</para>
    /// <para>When to use: By <see cref="Evaluate"/> once no skip applies.</para>
    /// <para>Expected outcome: The decision with the reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="seat">The seat that is asked.</param>
    private static BattleConsultDecision Decide(MatchState state, Battle battle, BeatPlayback playback, SeatId seat)
    {
        Owner own = Owner.Of(seat);
        ImmutableArray<SubUnit> removed = [.. playback.RangedRemoved, .. playback.MeleeRemoved];
        ImmutableArray<string> removedOwn = [.. removed.Where(unit => unit.Owner == own).Select(unit => unit.Id.ToString())];
        ImmutableArray<ConsultOverride> overrides = [.. removedOwn.Select(id => new ConsultOverride("unit_destroyed") { SubUnit = SubUnitId.TryParse(id) })];
        MatchSeat seatRow = state.Seats.First(candidate => candidate.Id == seat);
        var facts = new SubscriptionFacts(Combatants(battle, playback, own, removedOwn), [.. removed.Select(unit => unit.Id.ToString())], removedOwn, [.. playback.Infrastructure.Select(found => new Losses.InfrastructureEvent(found.Hex, found.Type, found.ChangedRubbleCount, found.DestroyedAirUnits))]);
        ImmutableArray<FiredSubscription> fired = ConsultEvents.Subscriptions(state, seatRow, facts);
        bool consult = overrides.Length > 0 || !fired.IsEmpty || !BeatActivityPolicy.SeatActed(state, battle, playback, seat) || BeatActivityPolicy.EnemyActed(state, battle, playback, seat);
        BattleConsultStatus status = consult ? BattleConsultStatus.Consult : BattleConsultStatus.NoNewConsult;
        return new BattleConsultDecision(status, seat, overrides, fired, consult && overrides.IsEmpty && fired.IsEmpty);
    }

    /// <summary>Lists the seat's sub-units that fought on the beat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildTacticalBeatResolutionReadyParticipants</c>: the seat's lost sub-units, and then those of its sub-units on the roster that the opposing party's moves list names. The reference reads only that list, so the lead of a battle with a human never has a march of its own here, and in a battle between two sides the list holds both parties' marches.</para>
    /// <para>When to use: By <see cref="Decide"/>.</para>
    /// <para>Expected outcome: The IDs, each once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle after the beat.</param>
    /// <param name="playback">The beat's playback.</param>
    /// <param name="own">The seat's owner.</param>
    /// <param name="removedOwn">The seat's lost sub-units.</param>
    private static ImmutableArray<string> Combatants(Battle battle, BeatPlayback playback, Owner own, ImmutableArray<string> removedOwn)
    {
        List<string> ids = [.. removedOwn];
        ImmutableArray<PlaybackMarch> moves = battle.Parties.Shape == BattleShape.TwoParty ? BeatActivityPolicy.AllMoves(playback) : playback.OpposingMoves;
        foreach (PlaybackMarch move in moves)
        {
            if (battle.SubUnits.Any(unit => unit.Id == move.Unit && unit.Owner == own) && !ids.Contains(move.Unit.ToString(), StringComparer.Ordinal))
            {
                ids.Add(move.Unit.ToString());
            }
        }

        return [.. ids.Distinct(StringComparer.Ordinal)];
    }

    /// <summary>Tells whether the roster alone ends the battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle between two sides ends when one of them has no sub-unit left. A battle with a human ends when the human or everyone else has none.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: True for a win, a loss or a mutual wipe-out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle after the beat.</param>
    private static bool RosterEnded(Battle battle)
    {
        IEnumerable<Owner> owners = battle.SubUnits.Select(unit => unit.Owner);
        return battle.Parties.Shape == BattleShape.TwoParty
            ? TacticalAnnihilation.OfTwoParties(owners, battle.Parties.Lead, battle.Parties.Opposing) is not null
            : TacticalAnnihilation.ShouldEnd(owners, battle.Parties.Lead);
    }

    /// <summary>Tells whether a seat is led by a commander and not a person.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isAiSeatId</c>.</para>
    /// <para>When to use: By <see cref="Seats"/> and <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: True for an AI seat of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    private static bool IsAi(MatchState state, SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai);

    /// <summary>Makes the decision of a step that skips.</summary>
    /// <remarks>
    /// <para>Purpose: A skip has no reasons.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: The decision with the status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The step.</param>
    /// <param name="seat">The seat, when one was found.</param>
    private static BattleConsultDecision Skipped(BattleConsultStatus status, SeatId? seat) => new(status, seat, [], [], false);
}
