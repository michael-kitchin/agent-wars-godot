using AgentWars.Core.Battles.Beats;

namespace AgentWars.Host.Protocol;

/// <summary>Sends the draft orders of a battle party after the host asked for them because the beat clock ran out.</summary>
/// <remarks>
/// <para>Purpose: Commits the party's orders for the beat without the player pressing Ready.</para>
/// <para>When to use: Only as the answer to a <see cref="SendNow"/> for a beat.</para>
/// <para>Expected outcome: The party is Ready with its orders, or with none when they were not legal, and an <see cref="OrdersDropped"/> says so. A message that was not asked for, or that comes for another beat, is rejected as stale.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beat">The beat that the orders are for.</param>
/// <param name="Orders">The draft orders.</param>
public sealed record TimedBeatReadyRequest(int Beat, BeatOrders Orders) : ClientMessage;
