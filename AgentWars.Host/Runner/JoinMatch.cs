using AgentWars.Core.Logging;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Runner;

/// <summary>Joins a hosted match as one scripted player.</summary>
/// <remarks>
/// <para>Purpose: The join mode. It connects to a host on this machine and plays one seat to the end.</para>
/// <para>When to use: Called by <see cref="MatchRunner"/>.</para>
/// <para>Expected outcome: A line such as <c>seat2 finished 10 turns</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class JoinMatch
{
    /// <summary>How long a joiner keeps looking for a host.</summary>
    /// <remarks>
    /// <para>Purpose: Lets either process start first.</para>
    /// <para>When to use: Used when connecting.</para>
    /// <para>Expected outcome: Thirty seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Connects and plays one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the joiner side of a two-process match.</para>
    /// <para>When to use: Called by <see cref="MatchRunner.RunAsync"/>.</para>
    /// <para>Expected outcome: The turns played.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The parsed options, which name the seat and the port.</param>
    /// <param name="cancellationToken">Ends the joiner early.</param>
    /// <exception cref="TimeoutException">No host answered within the limit.</exception>
    public static async Task<int> RunAsync(RunnerOptions options, CancellationToken cancellationToken)
    {
        GameLog.Debug("Joining port {0} as {1}", options.Port, options.JoinSeat);
        var transport = await SocketConnector.ConnectAsync(options.Port, ConnectTimeout, cancellationToken).ConfigureAwait(false);
        return await LoggedPlayer.PlayAsync(transport, options.JoinSeat ?? throw new InvalidOperationException("The join mode needs a seat."), cancellationToken).ConfigureAwait(false);
    }
}
