using System.Collections.Frozen;

namespace AgentWars.Presentation.Commanders;

/// <summary>The control tip of each tool group cell.</summary>
/// <remarks>
/// <para>Purpose: One sentence for each group id, in the reference's words. A new id has no tip, so none is invented.</para>
/// <para>When to use: When the cells of the Commanders tab are built.</para>
/// <para>Expected outcome: The sentence of a known id, or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ToolGroupTips
{
    /// <summary>The tips by group id.</summary>
    private static readonly FrozenDictionary<string, string> Tips = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["precomputation"] = "Turn on a summary of units, hexes, and combat that is prepared before the model plans. The number counts uses in this consult, for every commander, and the button stays pressed while this is on.",
        ["events"] = "Turn this on to stop a background plan every turn. One plan still runs when the match starts, when you turn Run on, or when you turn this on, and the number counts uses in this consult, for every commander.",
        ["planning"] = "Let the opponent plan routes, measure distances, and look up the map and the rules. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
        ["assessment"] = "Let the opponent inspect nearby units and hexes. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
        ["estimation"] = "Let the opponent estimate the odds of a fight. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
        ["memory"] = "Let the opponent read notes it has saved. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
        ["orders"] = "Let the opponent look up standing orders. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
        ["production"] = "Let the opponent read and change build queues on the world map, not during a battle. The number counts uses in this consult, for every commander, and this does nothing when the model cannot use tools.",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Gives a group's tip.</summary>
    /// <remarks>
    /// <para>Purpose: Each cell shows the tip of its group.</para>
    /// <para>When to use: When a cell is built.</para>
    /// <para>Expected outcome: The sentence, or null for an unknown id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The group's id, or the Events cell's.</param>
    /// <returns>The tip, or null.</returns>
    public static string? Of(string id) => Tips.GetValueOrDefault(id);
}
