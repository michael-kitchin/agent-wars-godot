using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.State;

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
public sealed record ChangeOptionsRequest(bool AiMessages, AgreementOptions Agreements, AiOnlyBattles? AiOnlyBattles = null, string? BeatLimit = null, HumanBattles? HumanBattles = null, bool? SightCues = null) : ClientMessage
{
    /// <summary>The turn timer to set: "off", or 2, 3, 5, 10 or 15 minutes, or null to leave it.</summary>
    /// <remarks>
    /// <para>Purpose: A text and not a number, so that "off" and "leave it as it is" differ.</para>
    /// <para>When to use: By the host seat, during a match. It takes effect when the next turn opens.</para>
    /// <para>Expected outcome: Refused when it is none of the offered values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? TurnTimer { get; init; }

    /// <summary>What a drop does, or null to leave it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host change how the match treats a player who drops out.</para>
    /// <para>When to use: By the host seat, during a match.</para>
    /// <para>Expected outcome: Refused when it is not a known value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerDrops? PlayerDrops { get; init; }

    /// <summary>Which matches pause when nobody is connected, or null to leave it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host change the pause option.</para>
    /// <para>When to use: By the host seat, during a match.</para>
    /// <para>Expected outcome: Refused when it is not a known value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PauseOnDisconnect? PauseOnDisconnect { get; init; }

    /// <summary>The beat limit of a battle between two humans: "unlimited", or 20, 30, 40, 50 or 100, or null to leave it.</summary>
    /// <remarks>
    /// <para>Purpose: A text, like <see cref="BeatLimit"/>, so that "unlimited" and "leave it as it is" differ.</para>
    /// <para>When to use: By the host seat, during a match.</para>
    /// <para>Expected outcome: Refused when it is none of the offered values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? HumanBeatLimit { get; init; }
}
