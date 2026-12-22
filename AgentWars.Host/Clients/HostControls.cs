using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The requests that only the player in control of the match may make.</summary>
/// <remarks>
/// <para>Purpose: Gives the Players tab and the pause banner one method for each decision about other players: who is removed, who loses a seat, who is handed to an AI commander, what happens to a match that waits for a player. The host checks that the player is in control and refuses the request otherwise.</para>
/// <para>When to use: Through <see cref="SeatClient.Controls"/>.</para>
/// <para>Expected outcome: Each method sends one request and returns when it is written. A closed connection drops the request without an error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="send">Sends one message over the client's connection.</param>
public sealed class HostControls(Func<ClientMessage, Task> send)
{
    /// <summary>Removes a player from the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control sends a player away and frees the seat for their drops rule.</para>
    /// <para>When to use: When the player confirms a removal in the Players tab.</para>
    /// <para>Expected outcome: The player is told goodbye with the reason removed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The player's seat.</param>
    public Task RemovePlayerAsync(SeatId seat) => send(new RemovePlayerRequest(seat));

    /// <summary>Releases a seat that a player kept.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that was kept for a player who is away can then be taken by someone else.</para>
    /// <para>When to use: When the player in control opens the seat.</para>
    /// <para>Expected outcome: The seat is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public Task ReleaseSeatAsync(SeatId seat) => send(new ReleaseSeatRequest(seat));

    /// <summary>Hands a seat to an AI commander.</summary>
    /// <remarks>
    /// <para>Purpose: A match need not wait for a player who is away.</para>
    /// <para>When to use: When the player in control chooses the AI for a seat.</para>
    /// <para>Expected outcome: The seat plays under an AI commander, and the player may be given the seat back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public Task HandSeatToAiAsync(SeatId seat) => send(new HandSeatToAiRequest(seat));

    /// <summary>Answers the question that a drop opened.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether the match plays on with standing orders, hands the seat to the stand-in, opens the seat or keeps waiting.</para>
    /// <para>When to use: When the player answers the banner.</para>
    /// <para>Expected outcome: The pause ends or the question closes, or a rejection arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that dropped.</param>
    /// <param name="answer">The answer.</param>
    public Task AnswerDropAsync(SeatId seat, DropAnswer answer) => send(new AnswerDropRequest(seat, answer));

    /// <summary>Switches waiting for a player on or off.</summary>
    /// <remarks>
    /// <para>Purpose: A match that waits for a seat stays held until the player is back.</para>
    /// <para>When to use: When the player in control flips the switch of a seat in the Players tab.</para>
    /// <para>Expected outcome: The host keeps the choice until it is turned off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="wait">Whether the match waits for that seat.</param>
    public Task WaitForPlayerAsync(SeatId seat, bool wait) => send(new WaitForPlayerRequest(seat, wait));
}
