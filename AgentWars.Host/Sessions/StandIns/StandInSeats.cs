using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.StandIns;

/// <summary>The seats that the stand-in commander plays for players who are away.</summary>
/// <remarks>
/// <para>Purpose: Keeps the host's choice "stand-in" for a dropped seat, hands the seat over when the next planning phase opens (or at once when the seat is in a battle), and gives it back when its player returns.</para>
/// <para>When to use: Only the session's loop touches it. <see cref="Choose"/> comes from the pause, <see cref="Apply"/> from the turn cycle just before the consultations of a turn start, and <see cref="Returned"/> when a client holds the seat again.</para>
/// <para>Expected outcome: The seat changes only at those moments, so that a person's orders for the running turn are never resolved under the rules for AI sides. Nothing here ever uses another commander's key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">What the seats read and change.</param>
internal sealed class StandInSeats(StandInParts parts)
{
    /// <summary>The prime of the stride that the reference's random doctrine uses for each seat.</summary>
    private const uint DoctrineSeedStep = 104729;

    /// <summary>The doctrines that a random choice picks from.</summary>
    private static readonly Doctrine[] Drawn = [Doctrine.Aggressive, Doctrine.Balanced, Doctrine.Cautious];

    /// <summary>The seats whose stand-in was chosen and has not taken over yet.</summary>
    private readonly HashSet<SeatId> _pending = [];

    /// <summary>Whether a stand-in commander is set up.</summary>
    /// <remarks>
    /// <para>Purpose: The answer "stand-in" is refused without it.</para>
    /// <para>When to use: By the pause.</para>
    /// <para>Expected outcome: True when the session was given a set-up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsSetUp => parts.Setup is not null;

    /// <summary>Tells whether the choice for a seat waits for the next planning phase.</summary>
    /// <remarks>
    /// <para>Purpose: Lets tests and the pause see that nothing has changed yet.</para>
    /// <para>When to use: After <see cref="Choose"/>.</para>
    /// <para>Expected outcome: True until the hand-over or the player's return.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsPending(SeatId seat) => _pending.Contains(seat);

    /// <summary>Takes the host's choice of the stand-in for a seat whose player is away.</summary>
    /// <remarks>
    /// <para>Purpose: The seat stays a vacant human seat for the rest of the turn and plays what its player committed, or its standing orders. A seat that is fighting a battle changes at once, so that the stand-in can play the beats.</para>
    /// <para>When to use: By the pause, for the answer "stand-in".</para>
    /// <para>Expected outcome: Null when taken, or the refusal when no stand-in is set up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the dropped player.</param>
    public RequestRejected? Choose(SeatId seat)
    {
        if (parts.Setup is null)
        {
            return new RequestRejected(RejectionReason.NoStandIn, "No stand-in commander is set up.");
        }

        _pending.Add(seat);
        if (parts.Match.Battles.Parties.Contains(seat))
        {
            HandOver(seat);
        }

        return null;
    }

    /// <summary>Forgets a choice of the stand-in that has not taken effect.</summary>
    /// <remarks>
    /// <para>Purpose: The person in control may choose another answer before the next planning phase opens.</para>
    /// <para>When to use: When a seat is answered with something other than the stand-in.</para>
    /// <para>Expected outcome: The seat stays its player's. A seat that the stand-in already plays does not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Cancel(SeatId seat) => _pending.Remove(seat);

    /// <summary>Hands over every seat whose choice was made, as the next planning phase opens.</summary>
    /// <remarks>
    /// <para>Purpose: The stand-in takes over before the consultations of the turn start, so that it plans like any commander.</para>
    /// <para>When to use: By the turn cycle, just before it starts a turn's consultations.</para>
    /// <para>Expected outcome: Each pending seat that is still away and in the match is a stand-in seat. A seat whose player came back, or that was knocked out, is forgotten. A seat whose player had already pressed Ready waits for the next turn, because a person's orders are resolved under the rules for people.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Apply()
    {
        foreach (SeatId seat in _pending.OrderBy(seat => seat.Number).ToArray())
        {
            if (parts.Seating.Current.Find(seat) is { Kind: SeatKind.Human } row && parts.Match.IsActive(seat) && parts.Claims.IsAway(row))
            {
                if (parts.Commitments().HasCommitted(seat))
                {
                    // A battle that began during planning opens the same turn again, and the dropped player's orders for it stand.
                    continue;
                }

                HandOver(seat);
            }
            else
            {
                _pending.Remove(seat);
            }
        }
    }

    /// <summary>Gives a seat back to its player.</summary>
    /// <remarks>
    /// <para>Purpose: Cancels the stand-in's consultation and drops its late answer, restores the human seat and takes back the stand-in's mark for the turn, so that the player decides for it. Orders already given stand.</para>
    /// <para>When to use: When a client holds the seat again, by a claim or by a rejoin.</para>
    /// <para>Expected outcome: True when the seat was a stand-in seat and changed, so that the views must be sent again. A seat that was only pending simply stays the player's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that its player holds again.</param>
    public bool Returned(SeatId seat)
    {
        _pending.Remove(seat);
        if (!parts.Seating.IsStandIn(seat))
        {
            return false;
        }

        GameLog.Info("{0} is held again by its player, and the stand-in leaves it", seat);
        parts.Consultations.Release(seat);
        if (parts.Match.Battles.Parties.Contains(seat))
        {
            parts.Match.Battles.TakeBackBeat(seat);
        }

        parts.Match.Adopt(SeatHandover.FromStandIn(parts.Match.State, seat));
        parts.Keeper.Changed("standInLeft", state => SeatHandover.FromStandIn(state, seat));
        parts.Seating.Restore(seat);
        parts.Roster.Release(seat);
        parts.Match.SetLedSeats(parts.Roster.LedSeats);
        parts.Commitments().Withdraw(seat);
        LeaderChange.Forget(parts.Match, parts.Battling, seat);
        parts.Keeper.Recorder.WantFrame();
        if (parts.Match.Battles.Parties.Contains(seat))
        {
            parts.Battling.Forget(seat);
            parts.Match.Battles.Reshaped(seat);
        }

        parts.Keeper.Keep();
        return true;
    }

    /// <summary>Hands one seat to the stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: Changes the state, the session's seats and the commanders in one step of the loop.</para>
    /// <para>When to use: By <see cref="Choose"/> and <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The seat has kind AI with the mark, its own commander with its own memory, and a doctrine.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    private void HandOver(SeatId seat)
    {
        StandInSetup setup = parts.Setup!;
        _pending.Remove(seat);
        SeatDoctrine doctrine = DoctrineOf(setup.Doctrine, parts.Match.State.Seed, seat);
        GameLog.Info("{0} is played by the stand-in commander", seat);
        parts.Match.Adopt(SeatHandover.ToStandIn(parts.Match.State, seat, doctrine));
        parts.Keeper.Changed("standIn", state => SeatHandover.ToStandIn(state, seat, doctrine));
        parts.Seating.StandIn(seat);
        // With no model seat, planning was switched off for good. The stand-in is a model, so it switches it on again.
        bool idle = !parts.Roster.AnyCanPlan(parts.Match.IsActive);
        parts.Roster.Want(seat, new CommanderSetup(setup.Key, setup.ModelId, setup.Effort, setup.Sort));
        parts.Roster.Apply(seat);
        if (idle)
        {
            parts.Roster.SetPlanning(true);
        }

        parts.Match.SetLedSeats(parts.Roster.LedSeats);
        LeaderChange.Forget(parts.Match, parts.Battling, seat);
        parts.Keeper.Recorder.WantFrame();
        if (parts.Match.Battles.Parties.Contains(seat))
        {
            // Other battles keep their plans: nothing would tell a party that its Ready was taken back.
            parts.Battling.Forget(seat);
            parts.Match.Battles.Reshaped(seat);
        }

        parts.Keeper.Keep();
    }

    /// <summary>Works out the doctrine of the stand-in for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A random choice is a fixed function of the match seed and the seat number, so that it draws nothing from the match's random sources and a save and load give the same doctrine.</para>
    /// <para>When to use: By <see cref="HandOver"/>.</para>
    /// <para>Expected outcome: The chosen doctrine, or one of the three for a random choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The setup's choice.</param>
    /// <param name="seed">The match seed.</param>
    /// <param name="seat">The seat.</param>
    private static SeatDoctrine DoctrineOf(DoctrineChoice choice, uint seed, SeatId seat) => new(choice, choice switch
    {
        DoctrineChoice.Aggressive => Doctrine.Aggressive,
        DoctrineChoice.Balanced => Doctrine.Balanced,
        DoctrineChoice.Cautious => Doctrine.Cautious,
        _ => Drawn[(int)(unchecked(seed + ((uint)seat.Number * DoctrineSeedStep)) % (uint)Drawn.Length)],
    });
}
