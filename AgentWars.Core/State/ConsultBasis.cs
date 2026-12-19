using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>What decides which AI sides a match asks at its open turn or battle beat, as the match file keeps it.</summary>
/// <remarks>
/// <para>Purpose: A side is skipped when nothing important happened to it. The reason is the facts of the last turn, or the verdict on the last beat, and neither is in the state. The file keeps them so that a load asks exactly the sides that the uninterrupted match asks. The facts are kept and not the verdict, because the evaluation of a turn also changes the side's memory, and callbacks and unread messages are read when the side is asked.</para>
/// <para>When to use: Set by the host's keeper just before a write, and read and cleared by a load. Never shown to a client or written to a log.</para>
/// <para>Expected outcome: Null when the match has nothing to keep, as in a file from before the key. A load then asks every led side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The open turn. Facts for any other turn are ignored by a load.</param>
/// <param name="Seats">The facts of each seat that a model led when the last turn resolved, in seat order. A seat with no entry is asked.</param>
/// <param name="Removed">Every unit that the last turn removed.</param>
/// <param name="Destroyed">The infrastructure that the last turn destroyed.</param>
/// <param name="Battle">The sides that the open battle's next beat leaves alone, or null.</param>
public sealed record ConsultBasis(int Turn, ImmutableArray<SeatConsultFacts> Seats, ImmutableArray<UnitId> Removed, ImmutableArray<InfrastructureEvent> Destroyed, BattleSkips? Battle)
{
    /// <summary>Makes the stored facts of the last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Cuts the facts down to a list with one entry for each led seat.</para>
    /// <para>When to use: By the host's keeper.</para>
    /// <para>Expected outcome: A basis with no seat entry when the facts have none, and the facts' own order of seats otherwise sorted by seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The open turn.</param>
    /// <param name="facts">The facts of the last turn, or null.</param>
    /// <param name="battle">The skipped sides of the open battle, or null.</param>
    public static ConsultBasis Of(int turn, TurnFacts? facts, BattleSkips? battle)
    {
        ImmutableArray<SeatConsultFacts> seats = facts is null ? [] : [.. facts.Marched.Keys.Union(facts.Observed.Keys).Union(facts.Combatants.Keys).Union(facts.RemovedBySeat.Keys).OrderBy(seat => seat.Number).Select(seat => new SeatConsultFacts(
            seat,
            facts.Combatants.GetValueOrDefault(seat, []),
            facts.RemovedBySeat.GetValueOrDefault(seat, []),
            facts.Marched.GetValueOrDefault(seat),
            facts.Observed.GetValueOrDefault(seat)))];
        return new ConsultBasis(turn, seats, seats.IsEmpty ? [] : facts!.Removed, seats.IsEmpty ? [] : facts!.Destroyed, battle);
    }

    /// <summary>Tells whether the basis holds anything.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no led seat and no battle writes no key.</para>
    /// <para>When to use: By the key's group.</para>
    /// <para>Expected outcome: True when there is a seat entry or a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Seats.IsEmpty && Battle is null;

    /// <summary>Makes the facts of the last turn again.</summary>
    /// <remarks>
    /// <para>Purpose: A load evaluates the open turn from the same facts as the match that was stopped.</para>
    /// <para>When to use: By a load, only when <see cref="Turn"/> is the open turn.</para>
    /// <para>Expected outcome: Facts that give each listed seat what it had, and an idle seat to every other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnFacts ToFacts() => new(
        Seats.ToImmutableDictionary(entry => entry.Seat, entry => entry.Combatants),
        Removed,
        Seats.ToImmutableDictionary(entry => entry.Seat, entry => entry.RemovedOwn),
        Destroyed,
        Seats.ToImmutableDictionary(entry => entry.Seat, entry => entry.Marched),
        Seats.ToImmutableDictionary(entry => entry.Seat, entry => entry.Observed));
}

/// <summary>What the last turn left behind for one seat.</summary>
/// <remarks>
/// <para>Purpose: One seat's part of the facts, so that an entry can be dropped alone.</para>
/// <para>When to use: As an entry of <see cref="ConsultBasis.Seats"/>.</para>
/// <para>Expected outcome: Equal to the facts' rows for the seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Combatants">The seat's units that fought.</param>
/// <param name="RemovedOwn">The seat's units that were removed.</param>
/// <param name="Marched">Whether the seat marched or crossed a hex.</param>
/// <param name="Observed">Whether another seat acted where this one could see it.</param>
public sealed record SeatConsultFacts(SeatId Seat, ImmutableArray<UnitId> Combatants, ImmutableArray<UnitId> RemovedOwn, bool Marched, bool Observed);

/// <summary>The led sides that a battle's next beat leaves alone.</summary>
/// <remarks>
/// <para>Purpose: The verdict after a beat is made once, so it is kept to be read again after a load.</para>
/// <para>When to use: As <see cref="ConsultBasis.Battle"/>.</para>
/// <para>Expected outcome: Valid only for the named battle and beat. A seat that is not listed is asked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's ID.</param>
/// <param name="Beat">The beat that the verdict is for.</param>
/// <param name="Skipped">The seats that were led, and that the policy did not ask.</param>
public sealed record BattleSkips(string Battle, int Beat, ImmutableArray<SeatId> Skipped);
