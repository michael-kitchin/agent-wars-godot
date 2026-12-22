using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Plays one scripted seat and logs how it ended.</summary>
/// <remarks>
/// <para>Purpose: Gives every mode the same per-player log line, which the two-process test reads.</para>
/// <para>When to use: Called by each mode for each seat this process plays.</para>
/// <para>Expected outcome: The line reads <c>seat1 finished 10 turns</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LoggedPlayer
{
    /// <summary>Plays the seat to the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the turns from the final view, because a joiner does not know the turn limit.</para>
    /// <para>When to use: Once for each seat this process plays, in any mode.</para>
    /// <para>Expected outcome: The number of turns played.</para>
    /// </remarks>
    /// <param name="transport">The player's end of the connection.</param>
    /// <param name="seat">The seat to play.</param>
    /// <param name="loadMap">Loads the map that the first view names.</param>
    /// <param name="cancellationToken">Ends the player early.</param>
    /// <exception cref="InvalidOperationException">The host rejected a request, such as a claim for a seat that is taken.</exception>
    /// <exception cref="IOException">The connection ended before the match did.</exception>
    /// <exception cref="FormatException">The host sent a line that is not a message.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<int> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, Func<string, GameMap> loadMap, CancellationToken cancellationToken)
    {
        GameLog.Debug("Playing {0}", seat);
        MatchView final = await ScriptedPlayer.PlayAsync(transport, seat, loadMap, cancellationToken).ConfigureAwait(false);
        int turns = final.TurnNumber - 1;
        GameLog.Info("{0} finished {1} turns", seat, turns);
        return turns;
    }

    /// <summary>Plays a joined seat through a connection that comes back by itself, and logs the result.</summary>
    /// <remarks>
    /// <para>Purpose: The console's join mode takes a seat in a lobby or a match and logs how many turns it played.</para>
    /// <para>When to use: By the join mode, after the connection signed in.</para>
    /// <para>Expected outcome: The number of turns that were played, and the line "seatN finished T turns".</para>
    /// <para>Exceptions: <see cref="JoinRefusedException"/> with the connection's sentence when the connection ended before the match did, so that the program ends with that sentence and no stack. <see cref="InvalidOperationException"/> for a request that the host rejected.</para>
    /// </remarks>
    /// <param name="connection">The signed-in connection.</param>
    /// <param name="seat">The seat to take or to claim.</param>
    /// <param name="loadMap">Loads a map by its ID.</param>
    /// <param name="homeFor">Gives the home that the seat asks for on a map.</param>
    /// <param name="cancellationToken">Ends the play.</param>
    public static async Task<int> PlayAsync(RemoteConnection connection, SeatId seat, Func<string, GameMap> loadMap, Func<string, SeatId, string?> homeFor, CancellationToken cancellationToken)
    {
        GameLog.Debug("Playing {0} over a connection", seat);
        MatchView final;
        try
        {
            final = await ScriptedClientPlayer.PlayAsync(connection, seat, loadMap, homeFor, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException ended)
        {
            // The sentence is the goodbye that the connection heard, such as "The host has stopped.", and holds no address.
            throw new JoinRefusedException(ended.Message, ended);
        }

        int turns = final.TurnNumber - 1;
        GameLog.Info("{0} finished {1} turns", seat, turns);
        return turns;
    }
}
