using AgentWars.Core.Logging;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>The clients that are attached to a session.</summary>
/// <remarks>
/// <para>Purpose: Keeps the list of connections that still need disposing, starts each one when it attaches and frees what it holds when it drops.</para>
/// <para>When to use: From the session's loop only, one for each session.</para>
/// <para>Expected outcome: Every attached client is in <see cref="Clients"/> until its drop is handled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="claims">Which client holds which seat.</param>
/// <param name="observers">The observing clients.</param>
/// <param name="feed">What each client has been sent of the messages.</param>
/// <param name="cycle">Sends the views that follow a change of seats.</param>
/// <param name="standIns">The seats that the stand-in commander plays, which a returning player takes back.</param>
internal sealed class ClientRoster(SeatClaims claims, Observers observers, MessageFeed feed, TurnCycle cycle, StandIns.StandInSeats standIns)
{
    /// <summary>The attached clients.</summary>
    /// <remarks>
    /// <para>Purpose: Includes clients that have not claimed a seat, so the end of the match closes those too.</para>
    /// <para>When to use: From the loop and the closing of the session.</para>
    /// <para>Expected outcome: Every client that still needs disposing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<ClientConnection> Clients { get; } = [];

    /// <summary>Lists a new client and starts it.</summary>
    /// <remarks>
    /// <para>Purpose: The loop takes over a connection: its reader and writer start, and a returning player gets back the seat that is kept for them.</para>
    /// <para>When to use: When a <see cref="ClientAttached"/> event is read.</para>
    /// <para>Expected outcome: The client is listed and started, and seated when the hosted game named its seat. A returning player holds their seat and every client gets a view, while the old connection of that player, if the host still counts it, is cut off before anyone sees the swap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The new connection.</param>
    public void Attach(ClientConnection client)
    {
        Clients.Add(client);
        client.Start();
        if (client.StartSeat is { } seated && claims.TryClaim(client, seated) is null)
        {
            // The hosted game seated this connection when the match began, so there is no claim to wait for.
            GameLog.Info("{0} is held by its player from the start", seated);
            cycle.SendViews();
            return;
        }

        if (claims.Return(client) is not { } returned)
        {
            return;
        }

        if (returned.Previous is { } previous)
        {
            // The seat changed hands in this one step, so nobody sees it vacant. The old connection's drop finds no seat to free.
            observers.Replace(previous, client);
            feed.Forget(previous);
            previous.Retire(new Goodbye(GoodbyeReason.Replaced));
        }

        standIns.Returned(returned.Seat);
        GameLog.Info("{0} is held again by its returning player", returned.Seat);
        cycle.SendViews();
    }

    /// <summary>Frees a dropped client's seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat is vacant at once, and orders it already committed still count.</para>
    /// <para>When to use: When a client's reader reports that its connection ended.</para>
    /// <para>Expected outcome: The client is disposed, and if it held a seat, the remaining players see that seat as vacant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client that left.</param>
    public async Task DropAsync(ClientConnection client)
    {
        if (!Clients.Remove(client))
        {
            // A client that left on purpose was dropped already, and its connection reports the end a second time.
            return;
        }

        observers.Remove(client);
        feed.Forget(client);
        if (claims.Release(client) is { } seat)
        {
            GameLog.Info("{0} is vacant", seat);
            cycle.SendViews();
        }

        await client.DisposeAsync().ConfigureAwait(false);
    }
}
