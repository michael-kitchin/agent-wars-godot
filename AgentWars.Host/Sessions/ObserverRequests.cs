using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Answers the requests of observers.</summary>
/// <remarks>
/// <para>Purpose: Holds the rules for who may observe and how an observer asks for a turn, so the session loop only routes requests.</para>
/// <para>When to use: By <see cref="HostSession"/>, on its one thread.</para>
/// <para>Expected outcome: Each method returns null when it accepted the request, or the rejection to send.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match.</param>
/// <param name="observers">The observers.</param>
/// <param name="broadcast">Builds the views that observers look at.</param>
internal sealed class ObserverRequests(HostedMatch match, Observers observers, SessionBroadcast broadcast)
{
    /// <summary>Starts or changes the observing of a client.</summary>
    /// <remarks>
    /// <para>Purpose: Refuses observing while a human seat plays, except for a human who was knocked out when the match lets knocked-out players see every side. It also refuses a seat to watch that is missing or out. Otherwise the client observes and gets its view at once.</para>
    /// <para>When to use: On an observe request.</para>
    /// <para>Expected outcome: Null when accepted, or a refusal with <see cref="RejectionReason.ObserveRefused"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="request">The request.</param>
    /// <param name="humanPlays">Whether any human seat is still playing.</param>
    /// <param name="statuses">The public status of every seat.</param>
    /// <param name="seat">The seat the client holds, or null. A client that signed in over the network may watch only when it holds one, so a stranger cannot read every side or hold up the match.</param>
    public RequestRejected? Observe(ClientConnection client, ObserveRequest request, bool humanPlays, ImmutableArray<SeatStatus> statuses, SeatId? seat)
    {
        GameLog.Debug("Handling an observe request");
        if (client.PlayerId is not null && seat is null)
        {
            return new RequestRejected(RejectionReason.ObserveRefused, "Take a seat to watch the match.");
        }

        if (humanPlays && !KnockedOutMaySee(seat))
        {
            return new RequestRejected(RejectionReason.ObserveRefused, "A human seat is still playing.");
        }

        if (request.ViewAs is { } watched && !match.IsActive(watched))
        {
            return new RequestRejected(RejectionReason.ObserveRefused, $"{watched} is not playing.");
        }

        observers.Observe(client, request.ViewAs);
        client.Send(broadcast.ObserverViewFor(client, request.ViewAs, statuses));
        return null;
    }

    /// <summary>Tells whether a seat's player may watch every side while other humans still play.</summary>
    /// <remarks>
    /// <para>Purpose: The option "Knocked-out players see: Every side" lets a human who was knocked out watch, though others play. The watcher never holds up a turn, because turns wait for observers only once no human plays.</para>
    /// <para>When to use: By <see cref="Observe"/>.</para>
    /// <para>Expected outcome: True when the seat is out and the match option says every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat the client holds, or null.</param>
    private bool KnockedOutMaySee(SeatId? seat) =>
        seat is { } held && !match.IsActive(held) && match.State.Settings.Humans.KnockedOutSee == KnockedOutSee.EverySide;

    /// <summary>Records that an observer asked for the turn to resolve, or took the ask back.</summary>
    /// <remarks>
    /// <para>Purpose: With no human playing, the turn waits for every observer.</para>
    /// <para>When to use: On a Ready or an un-Ready from an observing client.</para>
    /// <para>Expected outcome: Null when accepted, or a stale-turn refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="turn">The turn in the request.</param>
    /// <param name="asking">True for a Ready.</param>
    public RequestRejected? Ask(ClientConnection client, int turn, bool asking)
    {
        GameLog.Debug("An observer {0} turn {1}", asking ? "asks for" : "takes back", turn);
        if (turn != match.State.TurnNumber)
        {
            return new RequestRejected(RejectionReason.StaleTurn, "That is not the current turn.");
        }

        observers.Ask(client, turn, asking);
        return null;
    }
}
