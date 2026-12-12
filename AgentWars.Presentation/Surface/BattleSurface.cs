using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>Builds the surface of one battle.</summary>
/// <remarks>
/// <para>Purpose: Uses the battle's cells, an azimuthal frame centered on the battle hex, the sampler at the pack's battle zoom and smooth heights, so that a ground drawn finer than its tiles shows no facets. Nothing else in <see cref="SurfaceBuilder"/> changes.</para>
/// <para>When to use: When a battle opens, off the main thread.</para>
/// <para>Expected outcome: A surface whose cells are the battle's tactical cells.</para>
/// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map.</para>
/// </remarks>
public static class BattleSurface
{
    /// <summary>Builds the surface of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the area, the frame and the builder.</para>
    /// <para>When to use: On a worker.</para>
    /// <para>Expected outcome: The surface.</para>
    /// <para>Exceptions: <see cref="ArgumentException"/> when the hex is not on the map. <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="pack">The map's elevation pack.</param>
    /// <param name="hex">The strategic hex of the battle.</param>
    /// <param name="cancellation">The cancellation of the work.</param>
    public static MapSurface Build(GameMap map, ElevationPack pack, HexCell hex, CancellationToken cancellation)
    {
        int tactical = map.Profile.Resolutions.Tactical;
        var cells = BattleArea.CellsFor(hex, map);
        SurfaceFrame frame = SurfaceFrames.ForBattle(cells, HexGrid.Center(hex), tactical);
        return SurfaceBuilder.Build(
            new SurfaceRequest { Frame = frame, Sampler = new ElevationSampler(pack, pack.Manifest.BattleZoom), Smooth = true, Cells = cells, Resolution = tactical },
            cancellation);
    }
}
