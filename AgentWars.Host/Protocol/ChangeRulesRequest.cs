using AgentWars.Core.Outcomes;

namespace AgentWars.Host.Protocol;

/// <summary>A request to change the victory rule, the turn limit and the bonuses during a match.</summary>
/// <remarks>
/// <para>Purpose: The host seat edits the rules while it plans a turn. It sits beside <see cref="ChangeOptionsRequest"/>, which sets the messages and agreements, and each request sets all of its own options at once.</para>
/// <para>When to use: Sent by the client of the host seat, or by the local observer of a match with no human seat.</para>
/// <para>Expected outcome: Accepted, the new values count from the resolution of the turn in progress and every client gets new views. A limit before the current turn, a limit that is not offered, a level that is not one of the levels, or a sender that may not change options is refused and changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rule">The victory rule.</param>
/// <param name="TurnLimit">The turn limit under the limit rule. Under the other rule it is ignored.</param>
/// <param name="Bonuses">The four bonus levels.</param>
public sealed record ChangeRulesRequest(VictoryRule Rule, int? TurnLimit, MatchBonusLevels Bonuses) : ClientMessage;
