using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Recording;

/// <summary>The facts of a battle's start.</summary>
/// <remarks>
/// <para>Purpose: The payload of <c>battle_started</c>.</para>
/// <para>When to use: Written with the write that starts a battle.</para>
/// <para>Expected outcome: The id, the hex and the parties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle's id.</param>
/// <param name="Hex">The strategic hex.</param>
/// <param name="Parties">The parties.</param>
public sealed record BattleStartedFacts(BattleId Battle, HexCell Hex, BattleParties Parties);
