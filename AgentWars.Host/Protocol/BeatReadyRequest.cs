using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A party commits its orders for the beat in progress.</summary>
/// <remarks>
/// <para>Purpose: The battle resolves a beat when every party is ready. The orders are checked as the reference checks a tactical commit, and a bad row refuses the whole request.</para>
/// <para>When to use: By a human party, or the local observer of an all-AI battle with empty orders.</para>
/// <para>Expected outcome: The beat is committed, or the request is rejected with its reason and nothing changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beat">The beat the orders are for, which must be the battle's current beat.</param>
/// <param name="Orders">The orders.</param>
public sealed record BeatReadyRequest(int Beat, BeatOrders Orders) : ClientMessage;
