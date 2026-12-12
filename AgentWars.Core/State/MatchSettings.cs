using AgentWars.Core.Outcomes;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>The options chosen when a match was created.</summary>
/// <remarks>
/// <para>Purpose: Holds the unit cap size, the win rule and whether fog of war applies.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Size">The match size, which sets the unit caps.</param>
/// <param name="Victory">The win rule and its limit.</param>
/// <param name="FogOfWar">Whether sides see only what their units see. It is stored now and used when the host plays this match.</param>
public sealed record MatchSettings(GameSize Size, VictorySettings Victory, bool FogOfWar);
