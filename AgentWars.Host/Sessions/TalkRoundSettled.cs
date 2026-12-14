using System.Collections.Immutable;
using AgentWars.Core.Talk;

namespace AgentWars.Host.Sessions;

/// <summary>A round of talks that ended.</summary>
/// <remarks>
/// <para>Purpose: Brings the results of the round back to the session's loop, so only the loop changes the match.</para>
/// <para>When to use: Posted by <see cref="TalkRounds"/>, exactly once for each round, for whatever reason it ended.</para>
/// <para>Expected outcome: The results by seat number. A round that failed as a whole holds none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn of the round. An event for an earlier turn is ignored.</param>
/// <param name="Results">What each seat's talk gave.</param>
internal sealed record TalkRoundSettled(int TurnNumber, ImmutableSortedDictionary<int, TalkResult> Results) : SessionEvent;
