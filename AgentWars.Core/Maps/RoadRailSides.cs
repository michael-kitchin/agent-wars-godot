using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>Which sides of one tactical cell carry a road or a railway.</summary>
/// <remarks>
/// <para>Purpose: Keeps the side flags in the pack's order, which is clockwise around the cell starting at the north-most side, so that a battle march can tell which neighbor a road leads to.</para>
/// <para>When to use: Read through <see cref="GameMap.RoadSides"/> and <see cref="GameMap.RailSides"/>.</para>
/// <para>Expected outcome: Five flags for a pentagon and six for any other cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Flags">One flag for each side, in the pack's order.</param>
public sealed record RoadRailSides(ImmutableArray<bool> Flags)
{
    /// <summary>Tells whether any side carries the road or railway.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller skip cells with no link at all.</para>
    /// <para>When to use: Before reading single sides.</para>
    /// <para>Expected outcome: True when at least one flag is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Any => Flags.Contains(true);
}
