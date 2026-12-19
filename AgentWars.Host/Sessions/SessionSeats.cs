using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>The seat list of a session, which changes when a seat is handed to an AI commander.</summary>
/// <remarks>
/// <para>Purpose: Lets the session, the claims and the turn cycle share one list whose kinds can change while the match runs.</para>
/// <para>When to use: Create one per session. Read <see cref="Current"/> each time, and never keep its value.</para>
/// <para>Expected outcome: <see cref="Current"/> always holds the kinds that the match state holds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="first">The seats when the session starts.</param>
internal sealed class SessionSeats(SeatList first)
{
    /// <summary>The list as it is now. Other threads may read it while the session replaces it.</summary>
    private SeatList _current = first;

    /// <summary>The seats as they are now.</summary>
    /// <remarks>
    /// <para>Purpose: The one list that every part of the session reads.</para>
    /// <para>When to use: Each time a seat's kind matters.</para>
    /// <para>Expected outcome: A list that is replaced, never changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatList Current => Volatile.Read(ref _current);

    /// <summary>The seats that the stand-in commander plays for a person who is away.</summary>
    private ImmutableHashSet<SeatId> _standIns = [];

    /// <summary>Tells whether the stand-in commander plays a seat now.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in seat has the AI kind in the list, so that consultations and orders work, and still belongs to a person.</para>
    /// <para>When to use: By every rule that asks whose seat it is and not who gives its orders.</para>
    /// <para>Expected outcome: True from the hand-over until the player returns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsStandIn(SeatId seat) => Volatile.Read(ref _standIns).Contains(seat);

    /// <summary>Tells whether a seat belongs to a person, whoever gives its orders.</summary>
    /// <remarks>
    /// <para>Purpose: The seats that count for "does a human play?", for the pause and for who may claim.</para>
    /// <para>When to use: In place of a check of the kind, wherever the question is whose seat it is.</para>
    /// <para>Expected outcome: True for a human seat and a stand-in seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool CountsAsHuman(Seat seat) => seat.Kind == SeatKind.Human || IsStandIn(seat.Id);

    /// <summary>The seats that belong to a person, in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: One list for the rules that ask about people.</para>
    /// <para>When to use: Each time the people of the match matter.</para>
    /// <para>Expected outcome: The human seats and the seats that the stand-in plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IEnumerable<Seat> Humans => Current.Seats.Where(CountsAsHuman);

    /// <summary>Makes a seat a stand-in seat in the list.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the match state after the stand-in took a seat.</para>
    /// <para>When to use: Once the state has taken the hand-over.</para>
    /// <para>Expected outcome: The seat has the AI kind and is marked as a person's.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the list.</para>
    /// </remarks>
    /// <param name="seat">The seat that the stand-in plays.</param>
    public void StandIn(SeatId seat)
    {
        HandOver(seat);
        Volatile.Write(ref _standIns, Volatile.Read(ref _standIns).Add(seat));
    }

    /// <summary>Gives a stand-in seat back to its person in the list.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the match state after the player returned.</para>
    /// <para>When to use: Once the state has taken the return.</para>
    /// <para>Expected outcome: The seat has the human kind again and is no longer a stand-in seat.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the list.</para>
    /// </remarks>
    /// <param name="seat">The seat that its player takes again.</param>
    public void Restore(SeatId seat)
    {
        GameLog.Debug("{0} is a human seat in the session's list again", seat);
        SeatList old = Current;
        if (old.Find(seat) is null)
        {
            throw new ArgumentException("The seat is not in the list.", nameof(seat));
        }

        Volatile.Write(ref _current, SeatList.Create(old.Seats.Select(row => row.Id == seat ? SeatKind.Human : row.Kind)));
        Volatile.Write(ref _standIns, Volatile.Read(ref _standIns).Remove(seat));
    }

    /// <summary>Makes a seat an AI seat in the list.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the match state after a handover.</para>
    /// <para>When to use: Once the state has taken the handover.</para>
    /// <para>Expected outcome: The seat has the AI kind, and the others are as they were.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the seat is not in the list.</para>
    /// </remarks>
    /// <param name="seat">The seat that became an AI seat.</param>
    public void HandOver(SeatId seat)
    {
        GameLog.Debug("{0} is an AI seat in the session's list", seat);
        SeatList old = Current;
        if (old.Find(seat) is null)
        {
            throw new ArgumentException("The seat is not in the list.", nameof(seat));
        }

        Volatile.Write(ref _current, SeatList.Create(old.Seats.Select(row => row.Id == seat ? SeatKind.Ai : row.Kind)));
    }
}
