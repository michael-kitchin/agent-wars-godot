using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Sends views, playbacks and the end of the match to the clients.</summary>
/// <remarks>
/// <para>Purpose: One place decides who gets what: a seated client gets its own view, an observer gets the view it looks at, and an observer never gets a seat's message. It builds each view for one seat or for every side only, which is how fog is enforced.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread.</para>
/// <para>Expected outcome: Clients without a seat or an observing role get nothing. A client that reads slowly may get only the newest of several seat views.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="claims">The seat claims.</param>
/// <param name="observers">The observers.</param>
internal sealed class SessionBroadcast(HostedMatch match, SeatClaims claims, Observers observers)
{
    /// <summary>Sends each client its own view.</summary>
    /// <remarks>
    /// <para>Purpose: Seated clients get a seat view and observers an observer view.</para>
    /// <para>When to use: After every change that other players can see.</para>
    /// <para>Expected outcome: A client that is both seated and observing gets the observer view only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="statuses">The public status of every seat.</param>
    public void SendViews(ImmutableArray<SeatStatus> statuses)
    {
        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client))
            {
                client.Send(new SeatViewUpdate(match.ViewFor(seat), statuses));
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            client.Send(new ObserverViewUpdate(ObserverView(viewAs), viewAs, statuses));
        }
    }

    /// <summary>Sends each client what it may watch of the turn that resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Each seat gets its own playback. An observer gets the playback that hides nothing, or that of the seat it watches as.</para>
    /// <para>When to use: Right after a turn resolves, before the new views and before the end of the match.</para>
    /// <para>Expected outcome: One <see cref="TurnPlayed"/> for each client that has a role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendPlaybacks()
    {
        if (match.LastResult is not { } result)
        {
            return;
        }

        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client) && result.Playbacks.FirstOrDefault(row => row.Seat == seat) is { } own)
            {
                client.Send(new TurnPlayed(own.Playback));
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            TurnPlayback? playback = viewAs is { } seat ? result.Playbacks.FirstOrDefault(row => row.Seat == seat)?.Playback : result.FullPlayback;
            if (playback is not null)
            {
                client.Send(new TurnPlayed(playback));
            }
        }
    }

    /// <summary>Sends the end of the match to each client.</summary>
    /// <remarks>
    /// <para>Purpose: A seated client gets its final view. An observer gets one message with the view it watches, also when its client holds a seat.</para>
    /// <para>When to use: Once, when the match has ended.</para>
    /// <para>Expected outcome: One <see cref="MatchEnded"/> for each client that has a role.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void SendEnd()
    {
        foreach ((SeatId seat, ClientConnection client) in claims.Holders)
        {
            if (!observers.Contains(client))
            {
                client.Send(new MatchEnded(match.ViewFor(seat)));
            }
        }

        foreach ((ClientConnection client, SeatId? viewAs) in observers.Watching)
        {
            client.Send(new MatchEnded(ObserverView(viewAs)) { IsObserver = true, ViewAs = viewAs });
        }
    }

    /// <summary>Builds the view that an observer looks at.</summary>
    /// <remarks>
    /// <para>Purpose: The view of every side, or the view of one seat.</para>
    /// <para>When to use: By the methods of this class, and by the session for a new observer.</para>
    /// <para>Expected outcome: A view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat watched as, or null for every side.</param>
    public MatchView ObserverView(SeatId? viewAs) => viewAs is { } seat ? match.ViewFor(seat) with { Diplomacy = SeatDiplomacy.None } : AllSidesView.For(match.Map, match.State);
}
