using AgentWars.Core.Battles;

namespace AgentWars.Host.Protocol;

/// <summary>The battle options that a client asks the host to change.</summary>
/// <remarks>
/// <para>Purpose: Keeps the four values together, so that a request that changes only messages and agreements carries none of them. It fills the request's existing fields and crosses no socket itself.</para>
/// <para>When to use: Pass it to <c>SeatClient.ChangeOptionsAsync</c> from the Match tab of Settings.</para>
/// <para>Expected outcome: The request holds exactly these values, and the host checks each of them and leaves one that did not change as it is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AiOnly">Which battles between AI sides an observer is offered.</param>
/// <param name="BeatLimit">The beat limit of an AI-only battle as the request writes it: "unlimited", or the beats as digits.</param>
/// <param name="WithHumans">Which battles Ready offers to players.</param>
/// <param name="HumanBeatLimit">The beat limit of a battle between two players as the request writes it: "unlimited", or the beats as digits.</param>
public sealed record BattleOptionValues(AiOnlyBattles AiOnly, string BeatLimit, HumanBattles WithHumans, string HumanBeatLimit);
