using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Lists the tactical cells with a feature in each strategic hex.</summary>
/// <remarks>
/// <para>Purpose: Damage and recounts look only at the cells that can have a feature, so they never scan all tactical cells.</para>
/// <para>When to use: When a map is built.</para>
/// <para>Expected outcome: For each strategic hex with at least one feature cell, the cells in cell order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FeatureCellIndex
{
    /// <summary>Builds the index.</summary>
    /// <remarks>
    /// <para>Purpose: Groups the cells with an urban, airport or seaport flag by their parent hex.</para>
    /// <para>When to use: Once for each map.</para>
    /// <para>Expected outcome: A dictionary that leaves out hexes without feature cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The tactical cells of the map.</param>
    /// <param name="resolutions">The map's resolutions, which give each cell's parent.</param>
    public static FrozenDictionary<HexCell, ImmutableArray<HexCell>> Build(IReadOnlyDictionary<HexCell, TacticalCell> cells, MapResolutions resolutions) =>
        cells.Where(pair => pair.Value.IsUrban || pair.Value.IsAirport || pair.Value.IsSeaport)
            .GroupBy(pair => resolutions.StrategicParentCell(pair.Key), pair => pair.Key)
            .ToFrozenDictionary(group => group.Key, group => ImmutableArray.CreateRange(group.Order()));
}
