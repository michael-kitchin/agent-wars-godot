using AgentWars.Core.Logging;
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
    /// <para>When to use: Called by each mode.</para>
    /// <para>Expected outcome: The number of turns played.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="transport">The player's end of the connection.</param>
    /// <param name="seat">The seat to play.</param>
    /// <param name="cancellationToken">Ends the player early.</param>
    public static async Task<int> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, CancellationToken cancellationToken)
    {
        GameLog.Debug("Playing {0}", seat);
        SeatView final = await ScriptedPlayer.PlayAsync(transport, seat, cancellationToken).ConfigureAwait(false);
        int turns = final.TurnNumber - 1;
        GameLog.Info("{0} finished {1} turns", seat, turns);
        return turns;
    }
}
