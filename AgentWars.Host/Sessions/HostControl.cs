using AgentWars.Core.Seats;
using AgentWars.Host.Connections;

namespace AgentWars.Host.Sessions;

/// <summary>Answers whose client makes the host's choices now.</summary>
/// <remarks>
/// <para>Purpose: Keeps the one rule about who may start the match, release and remove players, hand a seat to the AI and change the options. In a match that a player hosts it is the host seat. On a dedicated host nobody plays the host seat, so it is the player who signed in first among the connected players who hold a human seat. A stranger without a seat never has it, and it passes on while that player is away and comes back with them. Whoever has it may not change options or commanders on a dedicated host, because the settings file fixes them.</para>
/// <para>When to use: By every request that only the host may make, and by the turn cycle for the watcher whose Ready counts.</para>
/// <para>Expected outcome: The same answer for the same register and seats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="hostSeat">The seat of the player who hosts, or null.</param>
/// <param name="dedicated">Whether the host plays no seat itself.</param>
/// <param name="players">The register of players, or null in a match with no sign-in.</param>
/// <param name="seating">The seats as they are now.</param>
internal sealed class HostControl(SeatId? hostSeat, bool dedicated, PlayerRegister? players, SessionSeats seating)
{
    /// <summary>The seat of the player who hosts.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that cannot be removed.</para>
    /// <para>When to use: By the removal of a player.</para>
    /// <para>Expected outcome: Null on a dedicated host and in a match with no human host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? HostSeat => hostSeat;

    /// <summary>Whether the match runs on a dedicated host.</summary>
    /// <remarks>
    /// <para>Purpose: On a dedicated host nobody plays for the host, so a question that the person in control leaves unanswered may be answered by the other seated players.</para>
    /// <para>When to use: By the pause rule for who may answer a dropped player's question.</para>
    /// <para>Expected outcome: True for a dedicated host, false for a match that a player hosts and for solo play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Dedicated => dedicated;

    /// <summary>Tells whether a seat may change the options and the commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat does, or, with none, the host's own observer. A dedicated host has no one who does.</para>
    /// <para>When to use: By the requests that change options and commanders.</para>
    /// <para>Expected outcome: True for the host seat, or for the local observer of a match with no host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat that the client holds, or null.</param>
    /// <param name="localObserver">Whether the client is the host's own observer.</param>
    public bool MakesChoices(SeatId? seat, bool localObserver = false) => hostSeat is { } host ? seat == host : localObserver;

    /// <summary>Tells whether a client holds the control of the host.</summary>
    /// <remarks>
    /// <para>Purpose: Decides who may start the match, release and remove players and answer for a dropped one.</para>
    /// <para>When to use: By the requests that only the host may make.</para>
    /// <para>Expected outcome: In a match that a player hosts, the same as <see cref="MakesChoices"/>. On a dedicated host, true for the player who signed in first among those who are connected and hold a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="seat">The seat that the client holds, or null.</param>
    /// <param name="localObserver">Whether the client is the host's own observer.</param>
    public bool Controls(ClientConnection client, SeatId? seat, bool localObserver = false)
    {
        ArgumentNullException.ThrowIfNull(client);
        if (!dedicated)
        {
            return MakesChoices(seat, localObserver);
        }

        return client.PlayerId is { } id && string.Equals(Controller(), id, StringComparison.Ordinal);
    }

    /// <summary>Tells whether a watcher's request for the next turn is needed.</summary>
    /// <remarks>
    /// <para>Purpose: When every human is knocked out, a match that people watch waits for the watchers to ask for each turn. Over the network only the watcher with control has to, so one who walked away does not stop the others. The host's own client never signed in and keeps today's rule.</para>
    /// <para>When to use: By the turn cycle, for each observer.</para>
    /// <para>Expected outcome: True for a client of this process, and for a network client only when it has control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The observer.</param>
    /// <param name="seat">The seat that the observer holds, or null.</param>
    public bool MustAsk(ClientConnection client, SeatId? seat) => client.PlayerId is null || Controls(client, seat, client.IsLocal);

    /// <summary>Finds the player in control of a dedicated host.</summary>
    /// <remarks>
    /// <para>Purpose: The first player to sign in among the connected ones who hold a human seat.</para>
    /// <para>When to use: By <see cref="Controls"/>.</para>
    /// <para>Expected outcome: The player's ID, or null when no connected player holds a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string? Controller() =>
        players?.Players().FirstOrDefault(player => player.Connected && player.Seat is { } seat && seating.Current.Find(seat) is { Kind: SeatKind.Human })?.Id;
}
