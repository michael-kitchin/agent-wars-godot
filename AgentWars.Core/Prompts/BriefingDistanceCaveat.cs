using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Prompts;

/// <summary>The lines that warn a commander how its distances were measured.</summary>
/// <remarks>
/// <para>Purpose: Says whether distances are paths or grid hops, and how old intel may be.</para>
/// <para>When to use: Read by the briefing guide.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BriefingDistanceCaveat
{
    /// <summary>The line for a match with fog of war.</summary>
    /// <remarks>
    /// <para>Purpose: Says distances are paths when a path exists.</para>
    /// <para>When to use: Part of the caveat.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FogPathLine = "Nearest-enemy distances are march or sail path lengths when a path exists (otherwise a hop count). That length can be longer than one movement budget. Best Options This Turn Target Hexes are the one-step destinations already inside this turn's budget, including weather. Copy a Target Hex into explicit_move. Do not copy a farther hex from the printed path.";

    /// <summary>The line for a match without fog of war.</summary>
    /// <remarks>
    /// <para>Purpose: Says distances are grid hops.</para>
    /// <para>When to use: Part of the caveat.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OmniscientGridLine = "Nearest-enemy distances and threat ETAs are H3 grid hops (straight hex count), not march or sail paths. Best Options This Turn Target Hexes are this-turn legal dests; use plan_route only for dests not listed for that unit.";

    /// <summary>Writes the caveat lines for a match.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the lines that fit the fog setting.</para>
    /// <para>When to use: Called when the briefing guide is written.</para>
    /// <para>Expected outcome: One line without fog, and the staleness rule then the path line with fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fogOfWar">Whether the match has fog of war</param>
    public static ImmutableArray<string> Lines(bool fogOfWar)
    {
        GameLog.Trace("Writing the distance caveat, fog {0}", fogOfWar);
        return fogOfWar ? [GameRuleText.IntelStaleness(), FogPathLine] : [OmniscientGridLine];
    }
}
