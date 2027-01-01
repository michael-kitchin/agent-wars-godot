using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>Shows the result of a match that was over when it was loaded.</summary>
/// <remarks>
/// <para>Purpose: Reads the queue until one client has claimed a seat or asked to observe, sends it its view and the end of the match, and returns. Nothing is written and no consultation starts.</para>
/// <para>When to use: By the session's run for a finished loaded match, once.</para>
/// <para>Expected outcome: The state of the match. Every other request is refused as stale, so nothing changes the match.</para>
/// <para>Exceptions: <see cref="OperationCanceledException"/> when the session is stopped first.</para>
/// </remarks>
internal sealed class FinishedMatchServing
{
    /// <summary>The match that is shown.</summary>
    public required HostedMatch Match { get; init; }

    /// <summary>The session's events.</summary>
    public required SessionQueue Queue { get; init; }

    /// <summary>Handles the claim and observe requests.</summary>
    public required SessionRequests Requests { get; init; }

    /// <summary>Holds the commitments that are cleared for the shown state.</summary>
    public required TurnCycle Cycle { get; init; }

    /// <summary>Which client holds which seat.</summary>
    public required SeatClaims Claims { get; init; }

    /// <summary>The observing clients.</summary>
    public required Observers Observers { get; init; }

    /// <summary>Sends each client the messages it may read.</summary>
    public required MessageFeed Feed { get; init; }

    /// <summary>Sends the end of the match.</summary>
    public required SessionBroadcast Broadcast { get; init; }

    /// <summary>Waits for the first client that can be shown the result.</summary>
    /// <remarks>
    /// <para>Purpose: Serves the result of a match that has nothing left to play.</para>
    /// <para>When to use: Once, instead of the loop of a match that is still playing.</para>
    /// <para>Expected outcome: The state of the match, after the first seated or observing client has its view.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when <paramref name="stop"/> is cancelled.</para>
    /// </remarks>
    /// <param name="handle">Handles the attach and the drop of a client.</param>
    /// <param name="stop">Stops the wait.</param>
    public async Task<MatchState> ServeAsync(Func<SessionEvent, Task> handle, CancellationToken stop)
    {
        GameLog.Info("The loaded match is over on turn {0}, so it is only shown", Match.State.TurnNumber);
        foreach (MatchSeat seat in Match.State.Seats)
        {
            // As after the last turn of a played match, no seat is shown as planning.
            Cycle.Commitments.Commit(seat.Id, OrderSet.Empty);
        }

        while (true)
        {
            SessionEvent next = await Queue.ReadAsync(stop).ConfigureAwait(false);
            switch (next)
            {
                case RequestReceived { Request: ClaimSeatRequest or ObserveRequest } received:
                    Requests.Handle(received.Client, received.Request);
                    received.Client.Handled(received);
                    if (Claims.SeatOf(received.Client) is not null || Observers.Contains(received.Client))
                    {
                        Feed.Flush();
                        Broadcast.SendEnd();
                        return Match.State;
                    }

                    break;
                case RequestReceived { Request: ReplayTimelineRequest or ReplayTurnsRequest or ReplayStepRequest or ReplayBeatsRequest or ReplayBeatRequest } replay:
                    ReplayRequests.Refuse(replay.Client, replay.Request, "The match is over.");
                    replay.Client.Handled(replay);
                    break;
                case RequestReceived refused:
                    refused.Client.Send(new RequestRejected(RejectionReason.StaleTurn, "The match is over."));
                    refused.Client.Handled(refused);
                    break;
                case ClientAttached or ClientDropped:
                    await handle(next).ConfigureAwait(false);
                    break;
                default:
                    // A command for a commander would start a consultation or write the file, and a finished match does neither.
                    GameLog.Debug("Ignored a {0}, because the match is over", next.GetType().Name);
                    break;
            }
        }
    }
}
