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
