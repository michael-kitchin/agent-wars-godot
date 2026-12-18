using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>The seats whose answer for the turn is awaited.</summary>
/// <remarks>
/// <para>Purpose: A battle that opens a turn waits for these seats and for no others, so a seat that becomes an AI seat in the middle of it cannot hold the battle for ever.</para>
/// <para>When to use: A seat enters when a consultation, a stand-in plan or a talk wait starts for it, and leaves when its accepted answer is taken. The session's loop is the only writer.</para>
/// <para>Expected outcome: Empty when every seat that was asked has answered.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PendingSeats
{
    /// <summary>The seats.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the set.</para>
    /// <para>When to use: Read and changed on the session's loop.</para>
    /// <para>Expected outcome: A set of seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<SeatId> _seats = [];

    /// <summary>The seats as a read-only set.</summary>
    /// <remarks>
    /// <para>Purpose: The gate of the turn's opening reads it.</para>
    /// <para>When to use: Read by the turn cycle.</para>
    /// <para>Expected outcome: The live set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<SeatId> Seats => _seats;

    /// <summary>Adds a seat whose answer is awaited.</summary>
    /// <remarks>
    /// <para>Purpose: Records a started consultation.</para>
    /// <para>When to use: Where a consultation, a stand-in plan or a talk wait starts.</para>
    /// <para>Expected outcome: The seat is pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Add(SeatId seat) => _seats.Add(seat);

    /// <summary>Removes a seat whose answer was taken.</summary>
    /// <remarks>
    /// <para>Purpose: Records an accepted answer, or a seat that is not asked after all.</para>
    /// <para>When to use: When an accepted answer is taken.</para>
    /// <para>Expected outcome: The seat is not pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Remove(SeatId seat) => _seats.Remove(seat);

    /// <summary>Forgets every pending seat.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that a human starts during planning stops the consultations, and the sides are asked again after it.</para>
    /// <para>When to use: When the consultations begin again, or are stopped for a battle.</para>
    /// <para>Expected outcome: No seat is pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear() => _seats.Clear();
}
