using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>A real map with its prepared city, for the tests of merged blocks.</summary>
/// <remarks>
/// <para>Purpose: The merge tests read the same map, surface, urban cells and street grids.</para>
/// <para>When to use: Make one for each map a test checks.</para>
/// <para>Expected outcome: The city of the map, prepared once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MergedSamples
{
    /// <summary>The maps that the merge tests read.</summary>
    public static TheoryData<string> Maps => ["western_europe", "global"];

    /// <summary>Loads and prepares a map.</summary>
    /// <param name="maps">The shared maps.</param>
    /// <param name="mapId">The map.</param>
    public MergedSamples(MapFixture maps, string mapId)
    {
        Map = maps.Map(mapId);
        Surface = maps.MillerSurface(mapId);
        Spots = UrbanSpots.Prepare(Map, Surface);
        Hexes = [.. Map.Hexes.Keys.Where(Spots.Has).Order()];
    }

    /// <summary>The map.</summary>
    public GameMap Map { get; }

    /// <summary>The map's surface.</summary>
    public MapSurface Surface { get; }

    /// <summary>The prepared urban cells.</summary>
    public UrbanSpots Spots { get; }

    /// <summary>The hexes that have urban cells, in cell order.</summary>
    public ImmutableArray<HexCell> Hexes { get; }

    /// <summary>Gives the street grid of a hex, which must have one.</summary>
    /// <param name="hex">The strategic hex.</param>
    public StreetLattice Grid(HexCell hex) => StreetLattice.For(Map, Surface.Frame, hex, Map.Profile.Resolutions.TacticalChildrenOf(hex), StreetSizes.WorldSpacingShare)!;

    /// <summary>Gives the squares of a hex where a block may stand, read from the street overlay that draws them.</summary>
    /// <param name="hex">The strategic hex.</param>
    public HashSet<(int Column, int Row)> ClearSquares(HexCell hex) =>
    [
        .. Spots.Streets.Where(patch => patch.Hex == hex).SelectMany(patch => patch.Vertices.Chunk(4))
            .Select(corners => ((int)Math.Floor(corners.Average(corner => corner.U)), (int)Math.Floor(corners.Average(corner => corner.V)))),
    ];
}
