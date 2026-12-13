using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;

namespace AgentWars.Core.State;

/// <summary>Reads the features that tactical cells have now.</summary>
/// <remarks>
/// <para>Purpose: A cell's features are the map's own flags until damage stores a rubble entry for it.</para>
/// <para>When to use: By damage, recounts, fortification and strikes.</para>
/// <para>Expected outcome: Pure reads that never change the state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CellFeatures
{
    /// <summary>Finds the features of one tactical cell now.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the rubble entry when there is one, and the map's flags otherwise.</para>
    /// <para>When to use: Before a hit takes features away.</para>
    /// <para>Expected outcome: No features for a cell that is not on the map.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="cell">The tactical cell.</param>
    public static TacticalFeatures Now(GameMap map, MatchState state, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Now(map, state.Rubble, cell);
    }

    /// <summary>Finds the features of one tactical cell now, from a rubble dictionary.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test or a replay read features without a whole match state.</para>
    /// <para>When to use: When only the rubble is known.</para>
    /// <para>Expected outcome: The rubble entry when there is one, and the map's flags otherwise.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="rubble">The damaged cells and the features they keep.</param>
    /// <param name="cell">The tactical cell.</param>
    public static TacticalFeatures Now(GameMap map, ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(rubble);
        if (rubble.TryGetValue(cell, out TacticalFeatures kept))
        {
            return kept;
        }

        return map.TacticalCells.TryGetValue(cell, out TacticalCell found) ? new TacticalFeatures(found.IsUrban, found.IsAirport, found.IsSeaport) : default;
    }

    /// <summary>Lists the tactical cells of a hex that had a feature at the start, in cell order.</summary>
    /// <remarks>
    /// <para>Purpose: The only cells that can hold a feature or have it destroyed.</para>
    /// <para>When to use: By recounts and by the choice of a cell to hit.</para>
    /// <para>Expected outcome: An empty array for a hex without feature cells.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="hex">The strategic hex.</param>
    public static ImmutableArray<HexCell> Of(GameMap map, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.FeatureCells.TryGetValue(hex, out ImmutableArray<HexCell> cells) ? cells : [];
    }

    /// <summary>Counts the features of a hex now.</summary>
    /// <remarks>
    /// <para>Purpose: Each flag counts whether or not its cell is rubble, as the reference's rollup does.</para>
    /// <para>When to use: After a hit, and to read a hex's counts from the cells.</para>
    /// <para>Expected outcome: The urban cells, airports and seaports.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match state.</param>
    /// <param name="hex">The strategic hex.</param>
    public static HexInfrastructure Count(GameMap map, MatchState state, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(state);
        return Count(map, state.Rubble, hex);
    }

    /// <summary>Counts the features of a hex now, from a rubble dictionary.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test or a replay recount without a whole match state.</para>
    /// <para>When to use: When only the rubble is known.</para>
    /// <para>Expected outcome: The urban cells, airports and seaports.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="rubble">The damaged cells and the features they keep.</param>
    /// <param name="hex">The strategic hex.</param>
    public static HexInfrastructure Count(GameMap map, ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble, HexCell hex)
    {
        int urban = 0;
        int airports = 0;
        int seaports = 0;
        foreach (HexCell cell in Of(map, hex))
        {
            TacticalFeatures features = Now(map, rubble, cell);
            urban += features.IsUrban ? 1 : 0;
            airports += features.IsAirport ? 1 : 0;
            seaports += features.IsSeaport ? 1 : 0;
        }

        return new HexInfrastructure(urban, airports, seaports);
    }
}
