using System.Runtime.CompilerServices;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A human player whose play is a fixed function of the first view of each turn.</summary>
/// <remarks>
/// <para>Purpose: Plays a human seat in a match that is loaded again from a saved moment. It gives a build queue edit, a hire and a standing order, in that order, each only when its view does not show it yet, then the moves and fire of the scripted play, and Ready last. A player that starts from a state that already holds some of the edits gives only the rest, so the second run ends where the first one did.</para>
/// <para>When to use: As the player of every human seat in <see cref="ResumedRun"/>.</para>
/// <para>Expected outcome: The same orders for the same view. It answers each battle offer with Ignore, and it returns the final view when the match ends.</para>
/// <para>Exceptions: <see cref="IOException"/> when the host closes the connection before the match ends.</para>
/// </remarks>
internal static class ResumablePlayer
{
    /// <summary>Plays one seat to the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player's loop: claim, then plan once for each new turn.</para>
    /// <para>When to use: Once for each human seat, on its own task.</para>
    /// <para>Expected outcome: Returns the final view after the match ended.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for a rejection that the script does not expect.</para>
    /// </remarks>
    /// <param name="transport">The connection to the host.</param>
    /// <param name="seat">The seat to play.</param>
    /// <param name="map">The map of the match.</param>
    /// <param name="cancellationToken">Stops the player.</param>
    public static async Task<MatchView> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, GameMap map, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(map);
        await using ConfiguredAsyncDisposable closing = transport.ConfigureAwait(false);
        await transport.SendAsync(new ClaimSeatRequest(seat), cancellationToken).ConfigureAwait(false);
        int lastPlannedTurn = 0;
        while (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false) is { } message)
        {
            switch (message)
            {
                case MatchEnded ended:
                    return ended.FinalView;
                case BattleOfferUpdate offer:
                    await transport.SendAsync(new BattleChoiceRequest(offer.TurnNumber, null), cancellationToken).ConfigureAwait(false);
                    break;
                case RequestRejected { Reason: RejectionReason.StaleTurn or RejectionReason.InvalidEdit or RejectionReason.MessageRefused or RejectionReason.NoBattleOffer }:
                    // The turn resolved first, or an edit of the script did not fit: the next view says what stands.
                    break;
                case RequestRejected rejected:
                    throw new InvalidOperationException($"The host rejected a request: {rejected.Reason}. {rejected.Detail}");
                case SeatViewUpdate { View.Phase: MatchPhase.Planning } update when update.View.TurnNumber > lastPlannedTurn:
                    lastPlannedTurn = update.View.TurnNumber;
                    foreach (SeatEdit edit in MissingEdits(update.View, map))
                    {
                        await transport.SendAsync(new EditRequest(lastPlannedTurn, edit), cancellationToken).ConfigureAwait(false);
                    }

                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, ScriptedPlay.Plan(update.View, map).Orders), cancellationToken).ConfigureAwait(false);
                    break;
            }
        }

        throw new IOException("The host closed the connection before the match ended.");
    }

    /// <summary>Lists the edits that the view does not show yet, in the order they are given.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the player a function of its view: the queue holds infantry equal to the turn number, one hire order stands, and one unit has a standing march.</para>
    /// <para>When to use: At the first view of each turn, including the first view after a load.</para>
    /// <para>Expected outcome: Between none and three edits. A view that shows all three gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the turn.</param>
    /// <param name="map">The map of the match.</param>
    public static IReadOnlyList<SeatEdit> MissingEdits(MatchView view, GameMap map)
    {
        List<SeatEdit> edits = [];
        HexCell[] owned = [.. view.Controllers.Where(control => control.Owner == Owner.Of(view.Seat)).Select(control => control.Cell).Order()];
        if (owned.Length > 0 && !HoldsQueue(view, owned[0]))
        {
            edits.Add(new SetQueueEdit(owned[0], [new QueueEntry(QueueItem.Infantry, view.TurnNumber)]));
        }

        if (view.Own.HireOrders.IsDefaultOrEmpty && owned.Length > 0)
        {
            edits.Add(new PlaceHireEdit(HireKind.Raise, owned[^1], UnitType.Infantry, 1, null));
        }

        if (view.Own.StandingOrders.IsDefaultOrEmpty && ScriptedPlay.Plan(view, map).Orders.Moves is { IsDefaultOrEmpty: false } moves)
        {
            edits.Add(new AssignOrderEdit(moves[0].Unit, StandingOrderType.March, moves[0].To, null, null, [], null));
        }

        return edits;
    }

    /// <summary>Tells whether the view shows the wanted queue on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the queue edit is still to be given.</para>
    /// <para>When to use: By <see cref="MissingEdits"/>.</para>
    /// <para>Expected outcome: True when the plan of the hex has exactly one entry, infantry, as many as the turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the turn.</param>
    /// <param name="cell">The hex.</param>
    private static bool HoldsQueue(MatchView view, HexCell cell) =>
        !view.Own.Queues.IsDefaultOrEmpty && view.Own.Queues.Any(plan => plan.Cell == cell && plan.Queue.Length == 1 && plan.Queue[0] == new QueueEntry(QueueItem.Infantry, view.TurnNumber));
}
