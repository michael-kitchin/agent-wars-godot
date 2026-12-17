using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Seats;
using AgentWars.Core.Talk;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>The round of talks of one battle beat has ended.</summary>
/// <remarks>
/// <para>Purpose: Brings the words of the battle's commanders back to the session's loop, so only the loop changes the match.</para>
/// <para>When to use: Posted by <see cref="BattleConsultations"/> when every talk of the beat has settled or the round's limit has passed.</para>
/// <para>Expected outcome: One event for each round that was started and not stopped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle the round was for.</param>
/// <param name="Beat">The beat the round was for.</param>
/// <param name="Seats">The seats that talked and are consulted next.</param>
/// <param name="Results">What each seat's talk gave, by seat number.</param>
internal sealed record BattleTalkSettled(BattleId Battle, int Beat, ImmutableArray<SeatId> Seats, ImmutableSortedDictionary<int, TalkResult> Results) : SessionEvent;
