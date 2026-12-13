using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Finds the hex under a ray.</summary>
/// <remarks>
/// <para>Purpose: Casts the ray at the drawn ground, turns the hit into a latitude and longitude, and asks <see cref="HexGrid.CellAt"/> for the cell. A wrapping ground handles any X, so a ray from Godot passes through unchanged.</para>
/// <para>When to use: For a click on the map, and for tests against golden cells.</para>
/// <para>Expected outcome: The cell, or null when the ray misses the ground or the cell is not on the map.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SurfacePicker
{
    /// <summary>The cells that are on the map.</summary>
    /// <remarks>
    /// <para>Purpose: A fast membership test.</para>
    /// <para>When to use: By <see cref="CellAt"/>.</para>
    /// <para>Expected outcome: The surface's cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<HexCell> _cells;

    /// <summary>The resolution of the cells.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the grid which cell size to look up.</para>
    /// <para>When to use: By <see cref="CellAt"/>.</para>
    /// <para>Expected outcome: The resolution of the first cell, or 0 when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly int _resolution;

    /// <summary>Creates a picker for a surface.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers which cells are on the map.</para>
    /// <para>When to use: Once for each surface.</para>
    /// <para>Expected outcome: A picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    public SurfacePicker(MapSurface surface)
    {
        _cells = [.. surface.Cells];
        _resolution = surface.Cells.Length > 0 ? surface.Cells[0].Resolution : 0;
    }

    /// <summary>Finds the cell under a ray.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the ray cast and the hex lookup.</para>
    /// <para>When to use: When the player clicks.</para>
    /// <para>Expected outcome: The cell, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="ray">The ray in world space.</param>
    public HexCell? CellAt(DrawnGround ground, GroundRayStart ray)
    {
        GroundHit? hit = GroundRay.Cast(ground, ray);
        return hit is GroundHit found ? CellUnder(ground, found) : null;
    }

    /// <summary>Finds the cell under a hit.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the hit's world position back into a latitude and longitude.</para>
    /// <para>When to use: When the ray was already cast.</para>
    /// <para>Expected outcome: The cell, or null when it is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="hit">The hit.</param>
    public HexCell? CellUnder(DrawnGround ground, GroundHit hit)
    {
        LatLng point = ground.Surface.Frame.LatLngAtWorld(hit.X, hit.Z);
        HexCell cell = HexGrid.CellAt(point, _resolution);
        return _cells.Contains(cell) ? cell : null;
    }
}
