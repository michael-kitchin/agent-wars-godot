using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A party takes its commit for the beat back.</summary>
/// <remarks>
/// <para>Purpose: A human may change its orders until every party is ready.</para>
/// <para>When to use: Before the beat resolves.</para>
/// <para>Expected outcome: The seat has no orders for the beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Beat">The beat, which must be the battle's current beat.</param>
public sealed record BeatUnreadyRequest(int Beat) : ClientMessage;
