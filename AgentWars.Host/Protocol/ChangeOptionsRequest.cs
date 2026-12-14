using AgentWars.Core.Diplomacy;

namespace AgentWars.Host.Protocol;

/// <summary>A request to change the options for messages and agreements during a match.</summary>
/// <remarks>
/// <para>Purpose: Lets the host seat turn AI messages on or off and set each allowance for agreements, which the reference lets a player change between turns. The options fixed at the start, the allowance for knocked-out players and the reveal of direct messages, cannot be named here.</para>
/// <para>When to use: Sent by the client that holds the host seat, in any phase of the seat, also while it observes.</para>
/// <para>Expected outcome: The host applies both parts at once and sends every client a new view, or answers with a rejection.</para>
/// <para>Exceptions: None. A missing or unknown value is refused by the codec over a socket, and as invalid options in a process.</para>
/// </remarks>
/// <param name="AiMessages">Whether AI commanders talk to each other.</param>
/// <param name="Agreements">The allowance for each kind of agreement.</param>
public sealed record ChangeOptionsRequest(bool AiMessages, AgreementOptions Agreements) : ClientMessage;
