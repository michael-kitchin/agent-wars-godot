using AgentWars.Core.Battles;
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
/// <param name="AiOnlyBattles">The new mode of AI-only battles, which counts from the next offer, or null to leave it.</param>
/// <param name="BeatLimit">The new beat limit, 20, 30, 40, 50, 100 or <c>unlimited</c>, which counts from the next beat, or null to leave it.</param>
/// <param name="HumanBattles">The new mode of battles with humans, which counts from the next offer, or null to leave it.</param>
public sealed record ChangeOptionsRequest(bool AiMessages, AgreementOptions Agreements, AiOnlyBattles? AiOnlyBattles = null, string? BeatLimit = null, HumanBattles? HumanBattles = null, bool? SightCues = null) : ClientMessage;
