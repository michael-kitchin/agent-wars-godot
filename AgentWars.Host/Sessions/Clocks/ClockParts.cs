using AgentWars.Core.Seats;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions.Clocks;

/// <summary>What the clocks of a session read and act on.</summary>
/// <remarks>
/// <para>Purpose: Gathers the parts of the session that the clocks need, so that each clock takes one argument.</para>
/// <para>When to use: Made once by the session and passed to <see cref="HostClocks"/>.</para>
/// <para>Expected outcome: Every part is the session's own, so the clocks see the same seats, battles and commitments as the loop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ClockParts
{
    /// <summary>The match that the clocks read and, through the loop, act on.</summary>
    /// <remarks>
    /// <para>Purpose: The state, the map and the battle runner.</para>
    /// <para>When to use: By every clock.</para>
    /// <para>Expected outcome: The session's own match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HostedMatch Match { get; init; }

    /// <summary>Who holds each seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells which humans are connected and where a message goes.</para>
    /// <para>When to use: By every clock.</para>
    /// <para>Expected outcome: The session's own claims.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatClaims Claims { get; init; }

    /// <summary>The clients that watch.</summary>
    /// <remarks>
    /// <para>Purpose: A client that watches is no player, so no clock waits for it.</para>
    /// <para>When to use: By <see cref="ConnectedHumans"/>.</para>
    /// <para>Expected outcome: The session's own observers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Observers Observers { get; init; }

    /// <summary>The turn cycle.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether planning is open, holds the commitments that a clock makes, and sends the views.</para>
    /// <para>When to use: By the turn clock and the others when they commit or change what a client sees.</para>
    /// <para>Expected outcome: The session's own cycle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TurnCycle Cycle { get; init; }

    /// <summary>The handling of battle requests.</summary>
    /// <remarks>
    /// <para>Purpose: A beat that runs out and an offer that runs out go through the same code as the player's own request.</para>
    /// <para>When to use: By the beat clock and the offer clock.</para>
    /// <para>Expected outcome: The session's own handler.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleRequests Offers { get; init; }

    /// <summary>The clock that every countdown runs on.</summary>
    /// <remarks>
    /// <para>Purpose: Tests move it by hand.</para>
    /// <para>When to use: When a countdown is made.</para>
    /// <para>Expected outcome: The session's own time provider.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required TimeProvider Time { get; init; }

    /// <summary>Posts an event to the session's loop.</summary>
    /// <remarks>
    /// <para>Purpose: A countdown ends outside the loop and must reach it as an event.</para>
    /// <para>When to use: By the countdowns.</para>
    /// <para>Expected outcome: The event is queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<SessionEvent, Task> Post { get; init; }

    /// <summary>The seats whose players are connected and play.</summary>
    /// <remarks>
    /// <para>Purpose: The seats that a clock waits for and asks: human, still in the match, held by a client that is not just watching.</para>
    /// <para>When to use: Each time a clock looks at who is there.</para>
    /// <para>Expected outcome: A fresh list, so a clock may change the claims while it walks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<(SeatId Seat, ClientConnection Client)> ConnectedHumans() =>
        [.. Claims.Holders.Where(pair => IsActiveHuman(pair.Key) && !Observers.Contains(pair.Value)).Select(pair => (pair.Key, pair.Value))];

    /// <summary>Whether a seat is human and still in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Only a human seat that has not fallen has a player to wait for.</para>
    /// <para>When to use: By the clocks.</para>
    /// <para>Expected outcome: False for an AI seat and for a knocked-out one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsActiveHuman(SeatId seat) => Match.State.Seats.Any(row => row.Id == seat && row.Kind == SeatKind.Human && row.IsActive);
}
