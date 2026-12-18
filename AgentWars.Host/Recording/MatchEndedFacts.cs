using System.Collections.Immutable;
using AgentWars.Core.Outcomes;

namespace AgentWars.Host.Recording;

/// <summary>The facts of a match that its victory rule ended.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>match_ended</c>.</para>
/// <para>When to use: Written with the last frame.</para>
/// <para>Expected outcome: The result and each seat's place and tally.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Result">The result.</param>
/// <param name="Seats">Each seat's place and tally.</param>
public sealed record MatchEndedFacts(MatchResult Result, ImmutableArray<EndedSeat> Seats);
