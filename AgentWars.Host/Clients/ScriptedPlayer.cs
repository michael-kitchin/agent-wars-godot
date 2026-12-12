using System.Runtime.CompilerServices;
using AgentWars.Core.Commanders;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>A client that plays a human seat by following <see cref="StubOrderScript"/>.</summary>
/// <remarks>
/// <para>Purpose: Stands in for a person, so the host loop can be played in tests and by the console program.</para>
/// <para>When to use: Give it the client end of a transport and the seat to claim.</para>
/// <para>Expected outcome: It plays until the match ends and returns its final view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScriptedPlayer
{
    /// <summary>Claims a seat, readies once for each turn, and returns the final view.</summary>
    /// <remarks>
    /// <para>Purpose: Owns the transport it is given and closes it however it ends, so the host never waits for a client that has gone quiet. A rejection for a turn that has already resolved is ignored, because the newer view has already arrived.</para>
    /// <para>When to use: Once for each human seat in a scripted match.</para>
    /// <para>Expected outcome: The seat's view after the last turn.</para>
    /// </remarks>
    /// <param name="transport">The client's end of the connection.</param>
    /// <param name="seat">The seat to claim.</param>
    /// <param name="cancellationToken">Ends the player early.</param>
    /// <exception cref="ArgumentNullException">The transport is null.</exception>
    /// <exception cref="InvalidOperationException">The host rejected a request for any reason but a stale turn.</exception>
    /// <exception cref="IOException">The connection failed or closed before the match ended.</exception>
    /// <exception cref="FormatException">The host sent data that is not a message.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<SeatView> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        GameLog.Debug("Scripted player starting for {0}", seat);
        await using ConfiguredAsyncDisposable closing = transport.ConfigureAwait(false);
        await transport.SendAsync(new ClaimSeatRequest(seat), cancellationToken).ConfigureAwait(false);
        int lastPlannedTurn = 0;
        while (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false) is { } message)
        {
            switch (message)
            {
                case MatchEnded ended:
                    return ended.FinalView;
                case RequestRejected { Reason: RejectionReason.StaleTurn }:
                    // The turn resolved first, and the newer view has already arrived.
                    break;
                case RequestRejected rejected:
                    throw new InvalidOperationException($"The host rejected a request: {rejected.Reason}. {rejected.Detail}");
                case SeatViewUpdate update when update.View.TurnNumber > lastPlannedTurn:
                    lastPlannedTurn = update.View.TurnNumber;
                    await transport.SendAsync(new ReadyRequest(lastPlannedTurn, StubOrderScript.ChooseOrders(update.View)), cancellationToken).ConfigureAwait(false);
                    break;
            }
        }

        throw new IOException("The host closed the connection before the match ended.");
    }
}
