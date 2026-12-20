using System.Security.Cryptography;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>The client's side of a sign-in.</summary>
/// <remarks>
/// <para>Purpose: Reads the greeting, decides whether to go on, proves the password or the token, checks the host's own proof before it trusts anything else of the welcome, and gives back a transport for game messages. The fingerprint that goes into the proofs is the one this side saw in the handshake and never one from a message, so a host with another certificate than the one the player's token came from fails the check.</para>
/// <para>When to use: Right after the handshake, by the console's join mode, the reconnecting connection and the tests.</para>
/// <para>Expected outcome: A <see cref="SignInResult"/>. The client does not retry by itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SignInClient
{
    /// <summary>The longest the whole sign-in may take, once connected.</summary>
    /// <remarks>
    /// <para>Purpose: A host that goes quiet cannot hold a client for ever.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: Ten seconds, the same as the host's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    /// <summary>Signs in.</summary>
    /// <remarks>
    /// <para>Purpose: Runs steps 5 to 8 of the sign-in for a client.</para>
    /// <para>When to use: Once for each connection, with the transport of <see cref="SocketConnector.ConnectOnceAsync"/>.</para>
    /// <para>Expected outcome: A result. The transport is closed unless the result is a success.</para>
    /// </remarks>
    /// <param name="transport">The connected transport with its fingerprint, which this call now owns.</param>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="time">The clock of the time limit.</param>
    /// <param name="cancellationToken">Ends the sign-in.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled. The transport is closed.</exception>
    public static async Task<SignInResult> RunAsync(SocketTransport<SignInClientMessage, SignInHostMessage> transport, SignInAttempt attempt, TimeProvider time, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(attempt);
        ArgumentNullException.ThrowIfNull(time);
        try
        {
            using var limit = new CancellationTokenSource(Limit, time);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
            SignInResult result = await ExchangeAsync(transport, attempt, linked.Token).ConfigureAwait(false);
            if (result.Outcome != SignInOutcome.SignedIn)
            {
                await transport.DisposeAsync().ConfigureAwait(false);
            }

            return result;
        }
        catch (Exception exception) when (exception is OperationCanceledException or IOException or FormatException or ObjectDisposedException or System.Net.Sockets.SocketException)
        {
            await transport.DisposeAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            // Only a line that was not a sign-in marks a wrong program. A connection that was cut, or a limit that ran out, means a host that is busy.
            return exception is FormatException ? NotAHost() : Stopped(SignInOutcome.NoAnswer, RefusalTexts.NoAnswer);
        }
    }

    /// <summary>Makes the result for something that is not an Agent Wars host.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the one sentence for a host that did not speak the sign-in.</para>
    /// <para>When to use: By <see cref="RunAsync"/> and <see cref="ExchangeAsync"/>.</para>
    /// <para>Expected outcome: A result with the outcome <see cref="SignInOutcome.NotAHost"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static SignInResult NotAHost() =>
        Stopped(SignInOutcome.NotAHost, RefusalTexts.For(new Refused(RefusalReason.NotAHost, 0, string.Empty, null), SignInProtocol.Number, SignInProtocol.GameVersion));

    /// <summary>Makes a result that ended the sign-in.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the shape of a result with no transport.</para>
    /// <para>When to use: By <see cref="RunAsync"/> and <see cref="ExchangeAsync"/>.</para>
    /// <para>Expected outcome: A result with the outcome and the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outcome">The outcome.</param>
    /// <param name="message">The sentence.</param>
    private static SignInResult Stopped(SignInOutcome outcome, string message) => new(outcome, message, null, null, null);

    /// <summary>Runs the exchange itself.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the greeting, builds the request, reads the answer and checks the host's proof.</para>
    /// <para>When to use: By <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: A result. The transport is not closed here.</para>
    /// </remarks>
    /// <param name="transport">The connected transport.</param>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="cancellationToken">Ends the exchange.</param>
    private static async Task<SignInResult> ExchangeAsync(SocketTransport<SignInClientMessage, SignInHostMessage> transport, SignInAttempt attempt, CancellationToken cancellationToken)
    {
        SignInHostMessage? first = await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false);
        if (first is null)
        {
            // The connection ended before the host said anything, which is a host that is busy and not a wrong program.
            return Stopped(SignInOutcome.NoAnswer, RefusalTexts.NoAnswer);
        }

        if (first is not Greeting greeting)
        {
            return NotAHost();
        }

        bool rejoin = attempt.Rejoin is not null;
        if (rejoin && !attempt.Rejoin!.RunId.AsSpan().SequenceEqual(greeting.RunId))
        {
            return Stopped(SignInOutcome.OtherRun, "This host is not the one that kept your seat.");
        }

        bool typedPassword = !rejoin && !string.IsNullOrEmpty(attempt.Password);
        if (typedPassword && !PasswordKey.IsUsable(attempt.Password))
        {
            return Stopped(SignInOutcome.Refused, "The password must have 1 to 64 characters.");
        }

        if (typedPassword && !greeting.PasswordRequired)
        {
            return Stopped(SignInOutcome.PasswordNotUsed, RefusalTexts.NoPasswordNeeded);
        }

        ProofContext context;
        byte[] clientNonce = RandomNumberGenerator.GetBytes(ProofContext.NonceBytes);
        try
        {
            context = new ProofContext(SignInProtocol.Number, transport.Fingerprint, greeting.Nonce, clientNonce, greeting.Salt, greeting.RunId);
        }
        catch (ArgumentException)
        {
            return NotAHost();
        }

        (byte[]? passwordProof, string? playerId, byte[]? tokenProof, byte[]? expected) = await BuildProofsAsync(attempt, typedPassword, context, cancellationToken).ConfigureAwait(false);
        await transport.SendAsync(new SignInRequest(SignInProtocol.Number, SignInProtocol.GameVersion, attempt.Name, clientNonce, attempt.MapIds, passwordProof, playerId, tokenProof), cancellationToken).ConfigureAwait(false);
        switch (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false))
        {
            case Refused refusal:
                return new SignInResult(SignInOutcome.Refused, RefusalTexts.For(refusal, SignInProtocol.Number, SignInProtocol.GameVersion), null, null, refusal);
            case Welcome welcome:
                // The host's proof comes first: nothing else of the welcome is used when the host cannot prove itself.
                if (expected is not null && !SignInProof.Matches(expected, welcome.HostProof))
                {
                    return Stopped(SignInOutcome.WrongHost, RefusalTexts.WrongHost);
                }

                transport.RaiseLineLimit();
                return new SignInResult(SignInOutcome.SignedIn, string.Empty, transport.Reframe<ClientMessage, HostMessage>(), welcome, null) { RunId = greeting.RunId };
            case null:
                return Stopped(SignInOutcome.NoAnswer, RefusalTexts.NoAnswer);
            default:
                return NotAHost();
        }
    }

    /// <summary>Builds the proofs of the request and the proof to expect back.</summary>
    /// <remarks>
    /// <para>Purpose: A returning player proves the token, and a new player with a password proves the password, which is stretched off the calling thread because it takes about a third of a second. A player with neither sends no proof and expects none.</para>
    /// <para>When to use: By <see cref="ExchangeAsync"/>.</para>
    /// <para>Expected outcome: The password proof, the player's ID, the token proof and the host proof that must come back.</para>
    /// </remarks>
    /// <param name="attempt">What the player brings.</param>
    /// <param name="typedPassword">Whether the password is to be proved.</param>
    /// <param name="context">What the proofs are about.</param>
    /// <param name="cancellationToken">Ends the stretching.</param>
    private static async Task<(byte[]? PasswordProof, string? PlayerId, byte[]? TokenProof, byte[]? Expected)> BuildProofsAsync(SignInAttempt attempt, bool typedPassword, ProofContext context, CancellationToken cancellationToken)
    {
        if (attempt.Rejoin is { } rejoin)
        {
            return (null, rejoin.PlayerId, SignInProof.Create(ProofKind.ClientToken, rejoin.Token, context, rejoin.PlayerId), SignInProof.Create(ProofKind.HostToken, rejoin.Token, context, rejoin.PlayerId));
        }

        if (!typedPassword)
        {
            return (null, null, null, null);
        }

        PasswordKey key = await Task.Run(() => PasswordKey.Create(attempt.Password!, context.Salt), cancellationToken).ConfigureAwait(false);
        return (SignInProof.Create(ProofKind.ClientPassword, key.Bytes, context, null), null, null, SignInProof.Create(ProofKind.HostPassword, key.Bytes, context, null));
    }
}
