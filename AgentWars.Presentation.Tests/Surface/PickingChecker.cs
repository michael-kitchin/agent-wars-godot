using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Elevation;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>A point with the hex that the reference gives for it.</summary>
/// <remarks>
/// <para>Purpose: One golden fact for picking.</para>
/// <para>When to use: In <see cref="PickingChecker"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Point">The latitude and longitude.</param>
/// <param name="Cell">The cell that holds the point.</param>
internal readonly record struct GoldenPoint(LatLng Point, HexCell Cell);

/// <summary>What a picking check counted.</summary>
/// <remarks>
/// <para>Purpose: Lets a test assert how much was checked and report it.</para>
/// <para>When to use: As the result of <see cref="PickingChecker.Run"/>.</para>
/// <para>Expected outcome: Counts, with the first mismatches in <paramref name="Wrong"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Points">The golden points that lie on the map.</param>
/// <param name="PointsChecked">The points that were checked.</param>
/// <param name="TiltedRays">The tilted rays aimed at checked points.</param>
/// <param name="TiltedKept">The tilted rays that were not left out.</param>
/// <param name="AboveRays">The rays from above that were checked, none of which may be left out.</param>
/// <param name="Wrong">Descriptions of mismatches.</param>
internal sealed record PickingCounts(int Points, int PointsChecked, int TiltedRays, int TiltedKept, int AboveRays, ImmutableArray<string> Wrong)
{
    /// <summary>Describes the counts in one line.</summary>
    /// <remarks>
    /// <para>Purpose: The line that the test reports.</para>
    /// <para>When to use: After a check.</para>
    /// <para>Expected outcome: A sentence with each count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The name of the check.</param>
    public string Describe(string label) =>
        $"picking golden {label}: {PointsChecked} of {Points} points checked, {AboveRays} rays from above, {TiltedKept} of {TiltedRays} tilted rays kept ({TiltedRays - TiltedKept} left out as blocked by a ridge)";
}

/// <summary>Aims rays at a surface and compares the picked hex with the golden hex.</summary>
/// <remarks>
/// <para>Purpose: For each point, aims at the ground there from straight above, and from four sides at the two angles of <see cref="ViewAngles"/>. A tilted ray that a ridge stops is left out, found by comparing its hit with the point. A ray from above is never left out. The picked cell and the cell in the surface's cell numbers must both equal the golden cell. Points within one texel of a cell edge are left out. That distance is measured from the point itself, not from its texel's center, so no other point is left out.</para>
/// <para>When to use: By <see cref="PickingGoldenTests"/>.</para>
/// <para>Expected outcome: Counts and any mismatches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PickingChecker
{
    /// <summary>The distance in texels below which a point counts as on a cell edge.</summary>
    /// <remarks>
    /// <para>Purpose: A texel's center is up to 0.71 texels from a point in it, so a point nearer to an edge than that can share its texel with the neighbor. A point that is a whole texel away never does.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double EdgeTexels = 1.0;

    /// <summary>The angles between the slanted rays and the ground, in degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The camera's tilt, which is the ray through the middle of the screen, and the shallowest ray of the view, through the middle of its top edge.</para>
    /// <para>When to use: By <see cref="Run"/>.</para>
    /// <para>Expected outcome: 55 and 32.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<double> ViewAngles = [CameraPose.TiltDegrees, CameraPose.TiltDegrees - (CameraPose.FieldOfViewDegrees / 2.0)];

    /// <summary>Builds the surface of a map in a projection from the committed pack.</summary>
    /// <remarks>
    /// <para>Purpose: The real heights, cells and borders for the golden check.</para>
    /// <para>When to use: At the start of a check.</para>
    /// <para>Expected outcome: A surface at the strategic zoom, with sharp heights.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="projection">The projection.</param>
    public static MapSurface BuildSurface(GameMap map, IMapProjection projection)
    {
        using ElevationPack pack = ElevationPack.Open(PackFolder.Root(), map.Profile.Id);
        SurfaceFrame frame = SurfaceFrames.ForMap(map, projection, pack.Manifest.StrategicZoom);
        return SurfaceBuilder.Build(
            new SurfaceRequest { Frame = frame, Sampler = new ElevationSampler(pack, pack.Manifest.StrategicZoom), Smooth = false, Cells = [.. map.Hexes.Keys], Resolution = map.Profile.Resolutions.Strategic },
            CancellationToken.None);
    }

    /// <summary>Checks every point at one exaggeration.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the rays described above.</para>
    /// <para>When to use: Once for each exaggeration of a surface.</para>
    /// <para>Expected outcome: The counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground at the exaggeration.</param>
    /// <param name="candidates">The golden points, which may hold points that are not on the map.</param>
    public static PickingCounts Run(DrawnGround ground, IReadOnlyList<GoldenPoint> candidates)
    {
        MapSurface surface = ground.Surface;
        SurfaceFrame frame = surface.Frame;
        var picker = new SurfacePicker(surface);
        (double X, double Y, double Z)[] directions = [.. ViewAngles.SelectMany(angle =>
        {
            double across = Math.Cos(angle * Math.PI / 180.0);
            double down = -Math.Sin(angle * Math.PI / 180.0);
            return new[] { (across, down, 0.0), (-across, down, 0.0), (0.0, down, across), (0.0, down, -across) };
        })];
        int points = 0;
        int checkedPoints = 0;
        int tiltedRays = 0;
        int tiltedKept = 0;
        int aboveRays = 0;
        List<string> wrong = [];
        foreach (GoldenPoint golden in candidates)
        {
            if (Math.Abs(golden.Point.Latitude) > frame.Projection.MaxAbsLatitude || !surface.Cells.Contains(golden.Cell))
            {
                continue;
            }

            points++;

            TexelPoint texel = frame.TexelAt(golden.Point);
            int column = (int)Math.Floor(texel.Column);
            int row = (int)Math.Floor(texel.Row);
            if (row < 0 || row >= frame.Rows)
            {
                continue;
            }

            column = frame.Wraps ? ((column % frame.Columns) + frame.Columns) % frame.Columns : column;
            if (column < 0 || column >= frame.Columns || BorderDistanceGrid.DistanceFromEdge(frame, golden.Cell, golden.Point) <= EdgeTexels)
            {
                continue;
            }

            checkedPoints++;
            if (surface.CellAt(column, row) != golden.Cell)
            {
                wrong.Add($"cell numbers at {golden.Point}: {surface.CellAt(column, row)} not {golden.Cell}");
            }

            WorldPoint world = frame.WorldAt(golden.Point);
            double height = ground.HeightAt(world.X, world.Z);
            aboveRays++;
            HexCell? straight = picker.CellAt(ground, new GroundRayStart(world.X, ground.MaxHeight + 50.0, world.Z, 0, -1, 0));
            if (straight != golden.Cell)
            {
                wrong.Add($"above {golden.Point}: {straight} not {golden.Cell}");
            }

            foreach ((double dx, double dy, double dz) in directions)
            {
                tiltedRays++;
                double reach = (ground.MaxHeight + 50.0 - height) / -dy;
                var start = new GroundRayStart(world.X - (dx * reach), ground.MaxHeight + 50.0, world.Z - (dz * reach), dx, dy, dz);
                GroundHit? hit = GroundRay.Cast(ground, start);
                if (hit is not GroundHit found || Math.Abs(found.X - world.X) > 1e-3 || Math.Abs(found.Z - world.Z) > 1e-3)
                {
                    continue;
                }

                tiltedKept++;
                HexCell? picked = picker.CellUnder(ground, found);
                if (picked != golden.Cell)
                {
                    wrong.Add($"tilted {golden.Point}: {picked} not {golden.Cell}");
                }
            }
        }

        return new PickingCounts(points, checkedPoints, tiltedRays, tiltedKept, aboveRays, [.. wrong.Take(10)]);
    }

    /// <summary>Collects the golden points of a resolution from the recorded lookups.</summary>
    /// <remarks>
    /// <para>Purpose: Every <c>latLngToCell</c> case and every <c>cellToLatLng</c> center at the resolution.</para>
    /// <para>When to use: To build the list for a check.</para>
    /// <para>Expected outcome: Points with their cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="resolution">The resolution.</param>
    public static List<GoldenPoint> RecordedPoints(int resolution)
    {
        List<GoldenPoint> points = [];
        foreach (GoldenCase golden in H3GoldenFile.Read("latLngToCell").Where(golden => golden.Number(2) == resolution))
        {
            points.Add(new GoldenPoint(new LatLng(golden.Args[0].GetDouble(), golden.Args[1].GetDouble()), HexCell.Parse(golden.Answer.GetString() ?? string.Empty)));
        }

        foreach (GoldenCase golden in H3GoldenFile.Read("cellToLatLng"))
        {
            var cell = HexCell.Parse(golden.Text(0));
            if (cell.Resolution == resolution)
            {
                points.Add(new GoldenPoint(new LatLng(golden.Answer[0].GetDouble(), golden.Answer[1].GetDouble()), cell));
            }
        }

        return points;
    }

    /// <summary>Adds the center of each hex and the points 90 percent of the way to each corner.</summary>
    /// <remarks>
    /// <para>Purpose: A region has few recorded points, so each of its hexes gets seven of its own, with the hex as the answer.</para>
    /// <para>When to use: For the regional check.</para>
    /// <para>Expected outcome: Seven points for each cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes.</param>
    public static List<GoldenPoint> HexPoints(IEnumerable<HexCell> cells)
    {
        List<GoldenPoint> points = [];
        foreach (HexCell cell in cells)
        {
            LatLng center = HexGrid.Center(cell);
            points.Add(new GoldenPoint(center, cell));
            foreach (LatLng corner in HexGrid.Boundary(cell))
            {
                double longitude = center.Longitude + (0.9 * NormalizedDifference(corner.Longitude - center.Longitude));
                points.Add(new GoldenPoint(new LatLng(center.Latitude + (0.9 * (corner.Latitude - center.Latitude)), longitude), cell));
            }
        }

        return points;
    }

    /// <summary>Wraps a longitude difference into the range from -180 to 180 degrees.</summary>
    /// <remarks>
    /// <para>Purpose: A corner across the antimeridian is near its center.</para>
    /// <para>When to use: By <see cref="HexPoints"/>.</para>
    /// <para>Expected outcome: The short difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="difference">The difference in degrees.</param>
    private static double NormalizedDifference(double difference) => difference - (360.0 * Math.Round(difference / 360.0));
}
