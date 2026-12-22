using AgentWars.Core.Seats;

namespace AgentWars.Host.Replay;

/// <summary>Says through whose eyes a replayed turn is shown.</summary>
/// <remarks>
/// <para>Purpose: A seat sees the replay through its own fog, and a viewer of every side sees all of it.</para>
/// <para>When to use: When a replay step is built for a client or for the host player.</para>
/// <para>Expected outcome: Either a seat, or every side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat whose view is shown, or null for every side.</param>
public sealed record ReplayViewer(SeatId? Seat)
{
    /// <summary>Gets the viewer of every side.</summary>
    /// <remarks>
    /// <para>Purpose: Names the observer's and the finished match's view.</para>
    /// <para>When to use: For an observer, and after the match has ended.</para>
    /// <para>Expected outcome: A viewer with no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ReplayViewer EverySide { get; } = new((SeatId?)null);

    /// <summary>Gets a value saying whether this viewer sees every side.</summary>
    /// <remarks>
    /// <para>Purpose: Lets callers branch without comparing a seat to null.</para>
    /// <para>When to use: When a step is built or sent.</para>
    /// <para>Expected outcome: True when no seat is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEverySide => Seat is null;

    /// <summary>Gets the viewer of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seated player's view.</para>
    /// <para>When to use: For a client that holds a seat.</para>
    /// <para>Expected outcome: A viewer with that seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static ReplayViewer Of(SeatId seat) => new(seat);
}
