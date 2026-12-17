using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A party leaves the battle.</summary>
/// <remarks>
/// <para>Purpose: The battle ends after the beat in progress resolves, or at once when no human has committed a beat.</para>
/// <para>When to use: By a human party, or the local observer of an all-AI battle.</para>
/// <para>Expected outcome: The battle ends with the voluntary exit mapping.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ExitBattleRequest : ClientMessage;
