using System.Runtime.CompilerServices;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>A client that plays a human seat by following <see cref="ScriptedPlay"/>.</summary>
/// <remarks>
/// <para>Purpose: Stands in for a person, so the host loop can be played in tests and by the console program.</para>
/// <para>When to use: Give it the client end of a transport, the seat to claim and a way to load the map that the first view names.</para>
/// <para>Expected outcome: It plays until the match ends and returns its final view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScriptedPlayer
{
    /// <summary>Claims a seat, sends its edits and Ready once for each turn, and returns the final view.</summary>
    /// <remarks>
    /// <para>Purpose: Owns the transport it is given and closes it however it ends, so the host never waits for a client that has gone quiet. A rejection for a turn that has already resolved is ignored, because the newer view has already arrived. A rejected edit is ignored. A Ready refused for its moves is sent again with none, because the script is a best effort.</para>
    /// <para>When to use: Once for each human seat in a scripted match.</para>
    /// <para>Expected outcome: The seat's view after the last turn.</para>
    /// </remarks>
    /// <param name="transport">The client's end of the connection.</param>
    /// <param name="seat">The seat to claim.</param>
    /// <param name="loadMap">Loads the map with the ID the first view names, which the player does once.</param>
    /// <param name="cancellationToken">Ends the player early.</param>
    /// <param name="fightFirstOffer">True to fight the first hex of a battle offer. Otherwise every offer is ignored.</param>
    /// <exception cref="ArgumentNullException">The transport or the map loader is null.</exception>
    /// <exception cref="InvalidOperationException">The host rejected a request for any reason but a stale turn, a bad edit or bad moves.</exception>
    /// <exception cref="IOException">The host closed the connection before the match ended.</exception>
    public static async Task<MatchView> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, Func<string, GameMap> loadMap, CancellationToken cancellationToken, bool fightFirstOffer = false)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(loadMap);
        GameLog.Debug("Scripted player starting for {0}", seat);
        await using ConfiguredAsyncDisposable closing = transport.ConfigureAwait(false);
        await transport.SendAsync(new ClaimSeatRequest(seat), cancellationToken).ConfigureAwait(false);
        int lastPlannedTurn = 0;
        OrderSet? refusedOrders = null;
        OrderSet lastOrders = OrderSet.Empty;
        int received = 0;
        GameMap? map = null;
        while (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false) is { } message)
        {
            switch (message)
            {
                case MatchEnded ended:
                    GameLog.Info("{0} received {1} lines from other sides", seat, received);
                    return ended.FinalView;
                case MessagesUpdate lines:
                    received = (lines.IsRestart ? 0 : received) + lines.Messages.Count(line => line.From != seat);
                    break;
                case RequestRejected { Reason: RejectionReason.MessageRefused } refused:
                    // A line that the rules refuse, such as one to a side that has just fallen, is not worth stopping for.
                    GameLog.Debug("{0} was refused a line: {1}", seat, refused.Detail);
                    break;
                case BattleOfferUpdate offer:
                    await transport.SendAsync(new BattleChoiceRequest(offer.TurnNumber, fightFirstOffer && !offer.Offered.IsEmpty ? offer.Offered[0].Hex : null), cancellationToken).ConfigureAwait(false);
                    break;
                case BattleUpdate { View: { } fight } when fight.Lead.Seat == seat || fight.Opposing.Seat == seat:
                    // A scripted party commits an empty beat, and leaves after its third so that a battle always ends.
                    ClientMessage answer = fight.Beat > 3 ? new ExitBattleRequest() : new BeatReadyRequest(fight.Beat, BeatOrders.None);
                    await transport.SendAsync(answer, cancellationToken).ConfigureAwait(false);
                    break;
                case BattleUpdate { Notice.Ended: true } when refusedOrders is { } orders:
                    // A match loaded in an open battle refused the first Ready, and no newer view comes to plan again.
                    refusedOrders = null;
                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, orders), cancellationToken).ConfigureAwait(false);
                    break;
                case RequestRejected { Reason: RejectionReason.BattleInProgress }:
                    // A battle came first: ready again when it ends.
                    refusedOrders = lastOrders;
                    break;
                case RequestRejected { Reason: RejectionReason.NoBattleOffer or RejectionReason.NotInBattle }:
                    // The offer had passed.
                    break;
                case RequestRejected { Reason: RejectionReason.StaleTurn or RejectionReason.InvalidEdit }:
                    // The turn resolved first and the newer view has arrived, or an edit of the script did not fit the state.
                    break;
                case RequestRejected { Reason: RejectionReason.InvalidOrders } when lastPlannedTurn > 0:
                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, OrderSet.Empty), cancellationToken).ConfigureAwait(false);
                    break;
                case RequestRejected rejected:
                    throw new InvalidOperationException($"The host rejected a request: {rejected.Reason}. {rejected.Detail}");
                case SeatViewUpdate update when update.View.TurnNumber > lastPlannedTurn:
                    lastPlannedTurn = update.View.TurnNumber;
                    map ??= loadMap(update.View.MapId);
                    // The turn clock of a host that has one starts when this is heard, and a host without one ignores it.
                    await transport.SendAsync(new PlaybackFinishedRequest(lastPlannedTurn), cancellationToken).ConfigureAwait(false);
                    CommanderPlan plan = ScriptedPlay.Plan(update.View, map);
                    foreach (ClientMessage request in EditRequests.Group(lastPlannedTurn, plan.Edits))
                    {
                        await transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
                    }

                    foreach (StageMessageRequest line in ScriptedTalk.Requests(update.View))
                    {
                        await transport.SendAsync(line, cancellationToken).ConfigureAwait(false);
                    }

                    lastOrders = plan.Orders;
                    refusedOrders = null;
                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, plan.Orders), cancellationToken).ConfigureAwait(false);
                    break;
            }
        }

        throw new IOException("The host closed the connection before the match ended.");
    }
}
