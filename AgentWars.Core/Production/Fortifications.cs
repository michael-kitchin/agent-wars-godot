using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Production;

/// <summary>What a hex has fortified and what it can still fortify.</summary>
/// <remarks>
/// <para>Purpose: Answers the two questions that fortification items need: how many cells of a hex are fortified, and which urban cells can still be.</para>
/// <para>When to use: By production when it builds a fortification, and by the edits that check a queue.</para>
/// <para>Expected outcome: Counts and lists that follow the reference's rollup of tactical cells.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Fortifications
{
    /// <summary>Counts the fortified cells of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the fortified cells that the state keeps for the hex.</para>
    /// <para>When to use: To show the count and to compare with the reference.</para>
    /// <para>Expected outcome: The number of fortified cells, 0 for a hex with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static int FortifiedCount(MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Counting the fortified cells of {0}", hex);
        return state.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? cells) ? cells.Count : 0;
    }

    /// <summary>Lists the urban cells of a hex that can still be fortified.</summary>
    /// <remarks>
    /// <para>Purpose: A cell can be fortified when it is urban, not rubble and not fortified, which is how the reference counts a hex after bombing. The cells come from the map's tactical cells of the hex, and a neutral border hex counts like any other because the reference rolls up every tactical cell by its parent hex.</para>
    /// <para>When to use: When a fortification item is built and when a queue edit is checked.</para>
    /// <para>Expected outcome: The cells ordered by cell. Rubble does not exist in the match state yet, so callers pass an empty set until combat adds it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="rubble">The tactical cells that are rubble.</param>
    public static ImmutableArray<HexCell> FortifiableCells(GameMap map, MatchState state, HexCell hex, IReadOnlySet<HexCell> rubble)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(rubble);
        GameLog.Trace("Listing the fortifiable cells of {0}", hex);
        state.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified);
        return [.. HexGrid.Children(hex, map.Profile.Resolutions.Tactical)
            .Where(cell => map.TacticalCells.TryGetValue(cell, out TacticalCell found) && found.IsUrban && !rubble.Contains(cell) && fortified?.Contains(cell) != true)
            .Order()];
    }
}
