using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Clients;

/// <summary>What a sign-in came to.</summary>
/// <remarks>
/// <para>Purpose: Carries the signed-in transport and the welcome, or the sentence to show and the facts of a refusal. After any outcome but <see cref="SignInOutcome.SignedIn"/> the connection has been closed.</para>
/// <para>When to use: Returned by <see cref="SignInClient.RunAsync"/>.</para>
/// <para>Expected outcome: The message is a sentence with no address and nothing the host sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Outcome">How it ended.</param>
/// <param name="Message">The sentence to show when it did not succeed, or an empty text.</param>
/// <param name="Transport">The transport for game messages, or null.</param>
/// <param name="Welcome">The welcome, or null.</param>
/// <param name="Refusal">The refusal, or null.</param>
public sealed record SignInResult(SignInOutcome Outcome, string Message, SocketTransport<ClientMessage, HostMessage>? Transport, Welcome? Welcome, Refused? Refusal)
{
    /// <summary>The ID of the host's run, which a token is good for.</summary>
    /// <remarks>
    /// <para>Purpose: A client that signed in and later receives a seat's token needs the run's ID to rejoin with it.</para>
    /// <para>When to use: Read after a sign-in that succeeded.</para>
    /// <para>Expected outcome: The ID from the host's greeting, or null for any other outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public byte[]? RunId { get; init; }
}
