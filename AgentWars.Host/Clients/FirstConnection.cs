using System.Net.Sockets;
using AgentWars.Core.Logging;
using AgentWars.Core.Network;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>Opens a player's first connection to a host and signs in, with more tries while the host is slow.</summary>
/// <remarks>
/// <para>Purpose: A host accepts a socket before it can answer, for example while it is still starting or its computer is busy. A handshake or a sign-in that gets no answer is therefore tried again from the start until the time for the first connection is over, just as a socket that is refused is.</para>
/// <para>When to use: By <see cref="RemoteConnection.ConnectAsync"/>. Coming back to a kept seat has its own schedule.</para>
/// <para>Expected outcome: The sign-in's result, or the sentence that says why no connection could be made. An answer that will not change, such as a refusal or a program that is no host, ends the tries at once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FirstConnection
{
    /// <summary>Connects and signs in, and tries again while nothing answers.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one loop over whole tries. Each try has a new socket, handshake and proof.</para>
    /// <para>When to use: Once for each <see cref="RemoteConnection"/>.</para>
    /// <para>Expected outcome: No try starts after <see cref="RemoteConnectionOptions.FirstConnectTimeout"/>. A sign-in that has started keeps its own ten seconds.</para>
    /// </remarks>
    /// <param name="address">The host's address. It is never logged.</param>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="options">The clock, the network and the time limit.</param>
    /// <param name="cancellationToken">Ends the tries.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static async Task<FirstConnectionResult> RunAsync(HostAddress address, SignInAttempt attempt, RemoteConnectionOptions options, CancellationToken cancellationToken)
    {
        long started = options.Time.GetTimestamp();
        FirstConnectionResult? last = null;
        while (true)
        {
            TimeSpan left = options.FirstConnectTimeout - options.Time.GetElapsedTime(started);
            (FirstConnectionResult result, bool mayRetry) = await TryOnceAsync(address, attempt, options with { FirstConnectTimeout = left }, cancellationToken).ConfigureAwait(false);

            // A later try that only ran out of time says less than the one before it.
            last = result.Problem == RemoteTexts.Unreachable ? last ?? result : result;
            if (!mayRetry || options.Time.GetElapsedTime(started) + ConnectionRetry.RetryDelay >= options.FirstConnectTimeout)
            {
                return last;
            }

            GameLog.Info("The host did not answer in time, so the connection is tried again");
            await Task.Delay(ConnectionRetry.RetryDelay, options.Time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Runs one whole try.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which failures are worth another try: a handshake that used up its time and a sign-in with no answer.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: The result, and whether another try may help.</para>
    /// </remarks>
    /// <param name="address">The host's address.</param>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="options">The clock, the network and the time that is left.</param>
    /// <param name="cancellationToken">Ends the try.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    private static async Task<(FirstConnectionResult Result, bool MayRetry)> TryOnceAsync(HostAddress address, SignInAttempt attempt, RemoteConnectionOptions options, CancellationToken cancellationToken)
    {
        SocketTransport<SignInClientMessage, SignInHostMessage> transport;
        try
        {
            transport = await ConnectionRetry.RunAsync(token => options.Connect(address, token), options.FirstConnectTimeout, cancellationToken).ConfigureAwait(false);
        }
        catch (SecureChannelException exception)
        {
            return (new FirstConnectionResult(null, null, RemoteTexts.NotSecure), exception.TimedOut);
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or SocketException)
        {
            return (new FirstConnectionResult(null, null, RemoteTexts.Unreachable), false);
        }

        byte[] fingerprint = transport.Fingerprint;
        SignInResult signIn = await SignInClient.RunAsync(transport, attempt, options.Time, cancellationToken).ConfigureAwait(false);
        return (new FirstConnectionResult(signIn, fingerprint, null), signIn.Outcome == SignInOutcome.NoAnswer);
    }
}

/// <summary>How a first connection ended.</summary>
/// <remarks>
/// <para>Purpose: Keeps a connection that was never made apart from a sign-in that the host answered.</para>
/// <para>When to use: Returned by <see cref="FirstConnection.RunAsync"/>.</para>
/// <para>Expected outcome: Either <paramref name="SignIn"/> with its fingerprint, or <paramref name="Problem"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SignIn">The result of the sign-in, or null when no connection was made.</param>
/// <param name="Fingerprint">The fingerprint of the host's certificate, or null when no connection was made.</param>
/// <param name="Problem">The sentence for a connection that was not made, or null.</param>
internal sealed record FirstConnectionResult(SignInResult? SignIn, byte[]? Fingerprint, string? Problem);
