using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Surface;

/// <summary>Builds the surface frames of maps and battles.</summary>
/// <remarks>
/// <para>Purpose: Decides which rectangle of the plane is drawn, at what texel size and at what scale.</para>
/// <para>When to use: When a map or a battle is loaded.</para>
/// <para>Expected outcome: Frames whose hexes are about 10 world units wide.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SurfaceFrames
{
    /// <summary>How far a regional frame grows beyond its camera box, in degrees, as a share of the box.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves a margin for raised ground. It is below the 8% that the elevation tiles add, so the frame stays inside the tiles.</para>
    /// <para>When to use: By <see cref="ForMap"/>.</para>
    /// <para>Expected outcome: 5%.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double RegionMargin = 0.05;

    /// <summary>How far a battle frame grows beyond its cells, as a share of its size.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the edge cells off the edge of the ground.</para>
    /// <para>When to use: By <see cref="ForBattle"/>.</para>
    /// <para>Expected outcome: 2%.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double BattleMargin = 0.02;

    /// <summary>The texels along the longer side of a battle frame.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the detail of a battle's ground.</para>
    /// <para>When to use: By <see cref="ForBattle"/>.</para>
    /// <para>Expected outcome: 1,024.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BattleTexels = 1024;

    /// <summary>Builds the frame of a strategic map.</summary>
    /// <remarks>
    /// <para>Purpose: The global map covers the whole width and wraps, up to its projection's latitude limit. A region covers the box of <see cref="MapExtent.BoxForHexes"/> grown by 5% of its width and height in degrees, capped at 360 degrees of longitude and the projection's latitude limit, so that Eastern Europe, which is 352 degrees wide, never shows part of the world twice. The box stops at the Web Mercator limit of 85 degrees, so <see cref="LatitudeSpan"/> extends it over a polar hex. The texel size is that of the tile zoom.</para>
    /// <para>When to use: When the strategic map loads.</para>
    /// <para>Expected outcome: The frame, not wrapping for a region.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="projection">A cylindrical projection.</param>
    /// <param name="strategicZoom">The strategic tile zoom of the map's elevation pack.</param>
    /// <exception cref="ArgumentException">The projection is not cylindrical.</exception>
    public static SurfaceFrame ForMap(GameMap map, IMapProjection projection, int strategicZoom)
    {
        if (!projection.IsCylindrical)
        {
            throw new ArgumentException("A strategic map needs a cylindrical projection.", nameof(projection));
        }

        double texel = 2.0 * Math.PI / (ElevationTexels * Math.Pow(2, strategicZoom));
        int resolution = map.Profile.Resolutions.Strategic;
        double upk = MapScale.UnitsPerKilometer(resolution);
        double limit = projection.MaxAbsLatitude;
        if (map.Profile.IsGlobal)
        {
            double top = projection.Project(new LatLng(limit, 0)).Y;
            int rows = (int)Math.Ceiling(2.0 * top / texel);
            return Create(projection, (-Math.PI, top), (texel, (int)Math.Round(2.0 * Math.PI / texel), rows), (MapScale.EarthRadiusKilometers * upk, upk), true);
        }

        var cells = map.Hexes.Keys.ToList();
        MapExtentBox box = MapExtent.BoxForHexes(MapExtent.IntervalFromCenters(cells.Select(cell => HexGrid.Center(cell).Longitude)), cells)
            ?? throw new ArgumentException("The map has no hexes.", nameof(map));
        double growWidth = (box.East - box.West) * RegionMargin;
        double growHeight = (box.North - box.South) * RegionMargin;
        double west = box.West - growWidth;
        double east = box.East + growWidth;
        if (east - west > 360.0)
        {
            double middle = (box.West + box.East) / 2.0;
            west = middle - 180.0;
            east = middle + 180.0;
        }

        (double lowest, double highest) = LatitudeSpan(cells, box, resolution);
        double south = Math.Max(lowest - growHeight, -limit);
        double north = Math.Min(highest + growHeight, limit);
        double x0 = projection.Project(new LatLng(0, west)).X;
        double x1 = projection.Project(new LatLng(0, east)).X;
        double yNorth = projection.Project(new LatLng(north, 0)).Y;
        double ySouth = projection.Project(new LatLng(south, 0)).Y;
        double cosine = Math.Cos((south + north) / 2.0 * Math.PI / 180.0);
        return Create(
            projection,
            (x0, yNorth),
            (texel, (int)Math.Ceiling((x1 - x0) / texel), (int)Math.Ceiling((yNorth - ySouth) / texel)),
            (MapScale.EarthRadiusKilometers * cosine * upk, upk),
            false);
    }

    /// <summary>Gives the latitudes that a region's hexes reach.</summary>
    /// <remarks>
    /// <para>Purpose: The camera box clamps latitudes to what Web Mercator can show, which would leave the polar hex of Eastern Europe outside the frame, where it can be neither seen nor clicked.</para>
    /// <para>When to use: By <see cref="ForMap"/>, for a region.</para>
    /// <para>Expected outcome: The latitudes of the box, extended to the corners of every hex, and to 90 degrees when a hex holds that pole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The region's hexes.</param>
    /// <param name="box">The region's camera box.</param>
    /// <param name="resolution">The resolution of the hexes.</param>
    private static (double South, double North) LatitudeSpan(List<HexCell> cells, MapExtentBox box, int resolution)
    {
        double south = box.South;
        double north = box.North;
        HexCell southPole = HexGrid.CellAt(new LatLng(-90, 0), resolution);
        HexCell northPole = HexGrid.CellAt(new LatLng(90, 0), resolution);
        foreach (HexCell cell in cells)
        {
            foreach (LatLng corner in HexGrid.Boundary(cell))
            {
                south = Math.Min(south, corner.Latitude);
                north = Math.Max(north, corner.Latitude);
            }

            south = cell == southPole ? -90.0 : south;
            north = cell == northPole ? 90.0 : north;
        }

        return (south, north);
    }

    /// <summary>Builds the frame of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the azimuthal projection centered on the battle hex. The frame is the box of all cell corners on the plane, grown by 2%, with 1,024 texels along its longer side. The plane is true to scale at its center, so the scale has no cosine. The resolution is the map's tactical one, so a battle cell is about 10 units wide like a strategic hex.</para>
    /// <para>When to use: When a battle opens.</para>
    /// <para>Expected outcome: A frame that does not wrap.</para>
    /// </remarks>
    /// <param name="cells">The battle's cells.</param>
    /// <param name="center">The center of the battle hex.</param>
    /// <param name="resolution">The map's tactical resolution.</param>
    /// <exception cref="ArgumentException">There are no cells.</exception>
    public static SurfaceFrame ForBattle(IReadOnlyCollection<HexCell> cells, LatLng center, int resolution)
    {
        if (cells.Count == 0)
        {
            throw new ArgumentException("A battle needs cells.", nameof(cells));
        }

        var projection = new AzimuthalProjection(center);
        double minX = double.MaxValue;
        double maxX = double.MinValue;
        double minY = double.MaxValue;
        double maxY = double.MinValue;
        foreach (HexCell cell in cells)
        {
            foreach (LatLng corner in HexGrid.Boundary(cell))
            {
                PlanePoint plane = projection.Project(corner);
                minX = Math.Min(minX, plane.X);
                maxX = Math.Max(maxX, plane.X);
                minY = Math.Min(minY, plane.Y);
                maxY = Math.Max(maxY, plane.Y);
            }
        }

        double growX = (maxX - minX) * BattleMargin;
        double growY = (maxY - minY) * BattleMargin;
        minX -= growX;
        maxX += growX;
        minY -= growY;
        maxY += growY;
        double texel = Math.Max(maxX - minX, maxY - minY) / BattleTexels;
        double upk = MapScale.UnitsPerKilometer(resolution);
        return Create(
            projection,
            (minX, maxY),
            (texel, (int)Math.Ceiling((maxX - minX) / texel), (int)Math.Ceiling((maxY - minY) / texel)),
            (MapScale.EarthRadiusKilometers * upk, upk),
            false);
    }

    /// <summary>Pixels along one side of an elevation tile.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the texel size of a tile zoom, 2π / (256 · 2^zoom).</para>
    /// <para>When to use: By <see cref="ForMap"/>.</para>
    /// <para>Expected outcome: 256.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ElevationTexels = 256.0;

    /// <summary>Fills in a frame from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the long list of <see cref="SurfaceFrame"/> properties in one place.</para>
    /// <para>When to use: By the builders above.</para>
    /// <para>Expected outcome: The frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="projection">The projection.</param>
    /// <param name="corner">The plane X of the west edge and Y of the north edge.</param>
    /// <param name="grid">The texel size, the columns and the rows.</param>
    /// <param name="scale">The world units per plane unit and per kilometer.</param>
    /// <param name="wraps">Whether the frame wraps.</param>
    private static SurfaceFrame Create(IMapProjection projection, (double West, double North) corner, (double Texel, int Columns, int Rows) grid, (double UnitsPerPlane, double UnitsPerKilometer) scale, bool wraps) =>
        new()
        {
            Projection = projection,
            West = corner.West,
            North = corner.North,
            TexelSize = grid.Texel,
            Columns = grid.Columns,
            Rows = grid.Rows,
            UnitsPerPlane = scale.UnitsPerPlane,
            UnitsPerMeter = scale.UnitsPerKilometer / 1000.0,
            Wraps = wraps,
        };
}
