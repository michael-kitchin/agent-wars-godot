using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Checks that a piece on any hex stays visible over the ground.</summary>
/// <remarks>
/// <para>Purpose: For each hex of both maps, puts a one-layer piece there, at the lift above the ground at the hex center, and looks at it from 12 rotations at a tilt of 55 degrees and a distance of 60 units, at Default and High. The piece's middle and at least three of six rim points must be visible, which is tested with <see cref="GroundRay"/>. Hexes whose center lies beyond 84 degrees are left out.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No hex fails. A failure means the lift or the relief changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PieceVisibilityTests
{
    /// <summary>The shared loader of maps and surfaces.</summary>
    /// <remarks>
    /// <para>Purpose: Loads each map and builds each surface once.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>The test output.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the counts that the documents quote.</para>
    /// <para>When to use: By the checks.</para>
    /// <para>Expected outcome: The writer that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ITestOutputHelper _output;

    /// <summary>Takes the shared fixture and the test output.</summary>
    /// <remarks>
    /// <para>Purpose: Lets xunit pass the collection fixture and the output.</para>
    /// <para>When to use: Called by xunit.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    /// <param name="output">The test output.</param>
    public PieceVisibilityTests(MapFixture maps, ITestOutputHelper output) => (_maps, _output) = (maps, output);

    /// <summary>Checks every hex of a map at both exaggerations.</summary>
    /// <remarks>
    /// <para>Purpose: The rule in the class comment.</para>
    /// <para>When to use: Run after a change to the lift or the ground.</para>
    /// <para>Expected outcome: No failing hex and a diagnostic line with the counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("global")]
    public void PiecesStayVisible(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        var baseGround = new DrawnGround(surface, 1.0);
        int resolution = map.Profile.Resolutions.Strategic;
        List<string> failures = [];
        int checkedHexes = 0;
        int skipped = 0;
        foreach (ReliefExaggeration setting in new[] { ReliefExaggeration.Default, ReliefExaggeration.High })
        {
            DrawnGround ground = baseGround.WithExaggeration(ExaggerationTable.Factor(setting, resolution, battle: false));
            foreach (HexCell cell in surface.Cells)
            {
                LatLng center = HexGrid.Center(cell);
                if (Math.Abs(center.Latitude) > 84.0)
                {
                    skipped++;
                    continue;
                }

                checkedHexes++;
                WorldPoint at = surface.Frame.WorldAt(center);
                for (int turn = 0; turn < 12; turn++)
                {
                    string problem = Problem(ground, at, turn * 30.0);
                    if (problem.Length > 0)
                    {
                        failures.Add($"{cell} {setting} turn {turn * 30}: {problem}");
                    }
                }
            }
        }

        _output.WriteLine($"piece visibility {mapId}: {checkedHexes} hex checks at 12 rotations, {skipped} left out beyond 84 degrees, {failures.Count} failures");
        Assert.Empty(failures.Take(10));
    }

    /// <summary>Tells what is hidden for one piece and one camera, or an empty string.</summary>
    /// <remarks>
    /// <para>Purpose: The piece's middle must be visible, and at least three of six rim points.</para>
    /// <para>When to use: By <see cref="PiecesStayVisible"/>.</para>
    /// <para>Expected outcome: An empty string when the piece is visible enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="at">The hex center in the world.</param>
    /// <param name="turn">The camera's rotation in degrees.</param>
    private static string Problem(DrawnGround ground, WorldPoint at, double turn)
    {
        (double cx, double cy, double cz) = new CameraPose(at.X, at.Z, 60.0, turn).Position();
        double height = PieceGeometry.UndersideHeight(ground.HeightAt(at.X, at.Z)) + (PieceGeometry.LayerThickness / 2.0);
        if (!Visible(ground, (cx, cy, cz), (at.X, height, at.Z)))
        {
            return "center hidden";
        }

        int visibleRim = 0;
        for (int index = 0; index < 6; index++)
        {
            double angle = index * Math.PI / 3.0;
            visibleRim += Visible(ground, (cx, cy, cz), (at.X + (PieceGeometry.Radius * Math.Cos(angle)), height, at.Z + (PieceGeometry.Radius * Math.Sin(angle)))) ? 1 : 0;
        }

        return visibleRim >= 3 ? string.Empty : $"only {visibleRim} rim points visible";
    }

    /// <summary>Tells whether the ground leaves the line from the camera to a point clear.</summary>
    /// <remarks>
    /// <para>Purpose: Casts a ray at the ground and compares the hit with the point.</para>
    /// <para>When to use: By <see cref="Problem"/>.</para>
    /// <para>Expected outcome: True when the ground is hit beyond the point or not at all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="camera">The camera position.</param>
    /// <param name="point">The point.</param>
    private static bool Visible(DrawnGround ground, (double X, double Y, double Z) camera, (double X, double Y, double Z) point)
    {
        double dx = point.X - camera.X;
        double dy = point.Y - camera.Y;
        double dz = point.Z - camera.Z;
        double length = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        GroundHit? hit = GroundRay.Cast(ground, new GroundRayStart(camera.X, camera.Y, camera.Z, dx, dy, dz));
        return hit is not GroundHit found || found.Distance >= length - 0.05;
    }
}
