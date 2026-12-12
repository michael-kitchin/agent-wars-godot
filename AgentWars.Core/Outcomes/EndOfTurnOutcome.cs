using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Outcomes;

/// <summary>One knockout that the end of turn rules decided.</summary>
/// <remarks>
/// <para>Purpose: Holds the seat, the seat credited, the reasons and the shared place.</para>
/// <para>When to use: In <see cref="EndOfTurnOutcome"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that is knocked out.</param>
/// <param name="By">The other active seat that holds most of its home's original urban cells, or null.</param>
/// <param name="Reasons">Every knockout test that held, in the fixed order.</param>
/// <param name="Place">The place, which every seat knocked out on the same turn shares.</param>
public sealed record KnockoutDecision(SeatId Seat, SeatId? By, ImmutableArray<SeatOutReason> Reasons, int Place);

/// <summary>What happens at the end of a turn.</summary>
/// <remarks>
/// <para>Purpose: Holds the knockouts, the final places when seats are ranked, and the result when the match is over.</para>
/// <para>When to use: By <see cref="EndOfTurnRules.Decide"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Knockouts">The seats knocked out on this turn.</param>
/// <param name="FinalPlaces">The places of the ranked seats in seat order, empty while the match goes on.</param>
/// <param name="Result">The result, or null while the match goes on.</param>
public sealed record EndOfTurnOutcome(ImmutableArray<KnockoutDecision> Knockouts, ImmutableArray<SeatPlace> FinalPlaces, MatchResult? Result);
