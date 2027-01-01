using System.Net.Sockets;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Transports;

/// <summary>Tries again to open a socket until a host listens or the time is up.</summary>
/// <remarks>
/// <para>Purpose: Holds the retry loop apart from the single attempt of <see cref="SocketConnector"/>, so each caller decides whether to retry. A failed handshake is not retried here; <see cref="Clients.FirstConnection"/> does that for one that ran out of time.</para>
/// <para>When to use: By callers that start a client before its host may listen, such as the console's join mode and the tests.</para>
/// <para>Expected outcome: The result of the first attempt that succeeds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ConnectionRetry
{
    /// <summary>How long to wait between tries.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a joiner that started first from retrying without a pause.</para>
    /// <para>When to use: Between a failed try and the next one, here and in <see cref="Clients.FirstConnection"/>.</para>
    /// <para>Expected outcome: A quarter of a second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

    /// <summary>Runs an attempt again after each socket failure, until it succeeds or the timeout passes.</summary>
    /// <remarks>
    /// <para>Purpose: Only a socket failure is retried. Each failure logs one line at Info with the error code and nothing about the address.</para>
    /// <para>When to use: Around a single attempt to connect and sign in.</para>
    /// <para>Expected outcome: The result of the attempt.</para>
    /// </remarks>
    /// <typeparam name="TResult">What an attempt returns.</typeparam>
    /// <param name="attempt">One try. It must dispose what it opened when it fails.</param>
    /// <param name="timeout">How long to keep trying.</param>
    /// <param name="cancellationToken">Ends the tries early.</param>
    /// <exception cref="TimeoutException">No host answered within the timeout.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<TResult> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> attempt, TimeSpan timeout, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(timeout);
        try
        {
            while (true)
            {
                try
                {
                    return await attempt(limit.Token).ConfigureAwait(false);
                }
                catch (SocketException exception)
                {
                    GameLog.Info("No host answered yet ({0})", exception.SocketErrorCode);
                }

                await Task.Delay(RetryDelay, limit.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            GameLog.Info("No host answered in time");
            throw new TimeoutException("No host answered in time.", exception);
        }
    }
}
