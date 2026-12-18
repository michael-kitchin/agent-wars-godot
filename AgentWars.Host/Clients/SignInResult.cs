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
public sealed record SignInResult(SignInOutcome Outcome, string Message, SocketTransport<ClientMessage, HostMessage>? Transport, Welcome? Welcome, Refused? Refusal);
