using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the CPU copy of the drawn ground and the ray cast.</summary>
/// <remarks>
/// <para>Purpose: Proves the mesh grid, the diagonal split, the exaggeration table, flat ground, thin ridges, and picking at 179.9 and -179.9 degrees.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DrawnGroundTests
{
    /// <summary>The three strategic resolutions that have exaggeration numbers.</summary>
    /// <remarks>
    /// <para>Purpose: A shared list for the table test.</para>
    /// <para>When to use: By <see cref="ExaggerationTableHasThePlannedNumbers"/>.</para>
    /// <para>Expected outcome: 1, 2 and 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly int[] Resolutions = [1, 2, 3];

    /// <summary>Makes a small flat frame of 64 by 48 texels, 64 world units wide.</summary>
    /// <remarks>
    /// <para>Purpose: A frame whose mesh has one grid cell for each texel.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A non-wrapping Miller frame with 1 unit for each texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wraps">Whether the frame wraps.</param>
    private static SurfaceFrame Frame(bool wraps = false) => new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / 64.0,
        Columns = 64,
        Rows = 48,
        UnitsPerPlane = 64.0 / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = wraps,
    };

    /// <summary>The exaggeration table has the planned numbers and High is twice Default.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the numbers that the user accepted.</para>
    /// <para>When to use: Run after a change to the table.</para>
    /// <para>Expected outcome: 30, 15 and 10 for maps and 3.5, 2 and 1.5 for battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExaggerationTableHasThePlannedNumbers()
    {
        Assert.Equal(1.0, ExaggerationTable.Factor(ReliefExaggeration.Off, 1, battle: false));
        Assert.Equal([30.0, 15.0, 10.0], Resolutions.Select(resolution => ExaggerationTable.Factor(ReliefExaggeration.Default, resolution, battle: false)));
        Assert.Equal([3.5, 2.0, 1.5], Resolutions.Select(resolution => ExaggerationTable.Factor(ReliefExaggeration.Default, resolution, battle: true)));
        Assert.Equal(60.0, ExaggerationTable.Factor(ReliefExaggeration.High, 1, battle: false));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExaggerationTable.DefaultFor(4, battle: false));
    }

    /// <summary>The mesh has multiples of 16, nearly square cells, and at most 2,048 columns.</summary>
    /// <remarks>
    /// <para>Purpose: The grid rule of <see cref="SurfaceMesh"/>.</para>
    /// <para>When to use: Run after a change to the mesh.</para>
    /// <para>Expected outcome: The planned grid for the global and a small frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MeshGridFollowsTheRule()
    {
        var global = new SurfaceMesh(Frame() with { Columns = 8192, Rows = 6006, TexelSize = 2.0 * Math.PI / 8192.0, UnitsPerPlane = 76.0 });
        Assert.Equal(2048, global.Columns);
        Assert.Equal(1504, global.Rows);
        var small = new SurfaceMesh(Frame() with { Columns = 100, Rows = 90 });
        Assert.Equal(96, small.Columns);
        Assert.Equal(0, small.Rows % 16);
        var tiny = new SurfaceMesh(Frame() with { Columns = 10, Rows = 10 });
        Assert.Equal(16, tiny.Columns);
        Assert.Equal((0, 1, 17, 1, 18, 17), tiny.TriangleIndices(0, 0));
    }

    /// <summary>Flat ground gives the analytic answer for any ray.</summary>
    /// <remarks>
    /// <para>Purpose: A ray meets the plane at 100 m where the algebra says.</para>
    /// <para>When to use: Run after a change to the ray cast.</para>
    /// <para>Expected outcome: The hit lies at the height of the plane, on the ray.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlatGroundGivesTheAnalyticHit()
    {
        var ground = new DrawnGround(GroundFactory.Surface(Frame(), (_, _) => 100), 2.0);
        Assert.Equal(100 * 0.5 * 2.0, ground.HeightAt(3.3, -4.4), 6);
        GroundHit? hit = GroundRay.Cast(ground, new GroundRayStart(-20, 180, -10, 0.3, -1, 0.2));
        Assert.NotNull(hit);
        Assert.Equal(100.0, hit.Value.Y, 6);
        Assert.Equal(-20 + (hit.Value.Distance * 0.3 / Math.Sqrt(1.13)), hit.Value.X, 6);
        Assert.Null(GroundRay.Cast(ground, new GroundRayStart(0, 300, 0, 0, 1, 0)));
        Assert.Null(GroundRay.Cast(ground, new GroundRayStart(100, 300, 0, 0, -1, 0)));
    }

    /// <summary>Heights agree on both sides of the diagonal and follow the planned split.</summary>
    /// <remarks>
    /// <para>Purpose: The split runs from north-east to south-west, so the midpoint of that diagonal is the mean of those two vertices.</para>
    /// <para>When to use: Run after a change to the split.</para>
    /// <para>Expected outcome: Equal heights on both sides, and the mean at the midpoint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DiagonalIsNorthEastToSouthWest()
    {
        var ground = new DrawnGround(GroundFactory.Surface(Frame(), (column, row) => column == 30 && row == 20 ? 400 : column == 31 && row == 21 ? 1000 : 0), 1.0);
        SurfaceMesh mesh = ground.Mesh;
        double northEast = ground.VertexHeight(31, 20);
        double southWest = ground.VertexHeight(30, 21);
        double middleX = mesh.XAt(30.5);
        double middleZ = mesh.ZAt(20.5);
        Assert.Equal((northEast + southWest) / 2.0, ground.HeightAt(middleX, middleZ), 6);
        double above = ground.HeightAt(mesh.XAt(30.5 - 1e-6), mesh.ZAt(20.5 - 1e-6));
        double below = ground.HeightAt(mesh.XAt(30.5 + 1e-6), mesh.ZAt(20.5 + 1e-6));
        Assert.Equal(above, below, 3);
        Assert.Equal(ground.VertexHeight(30, 20), ground.HeightAt(mesh.XAt(30), mesh.ZAt(20)), 6);
    }

    /// <summary>Changing the exaggeration scales every height and shares the meters.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="DrawnGround.WithExaggeration"/> changes only the scale.</para>
    /// <para>When to use: Run after a change to the ground.</para>
    /// <para>Expected outcome: Heights, maximum and highest-within all scale by the ratio.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExaggerationScalesTheHeights()
    {
        var low = new DrawnGround(GroundFactory.Surface(Frame(), (column, row) => (column * 10) + row - 100), 1.0);
        DrawnGround high = low.WithExaggeration(3.0);
        Assert.Equal(3.0 * low.HeightAt(5.5, 2.5), high.HeightAt(5.5, 2.5), 6);
        Assert.Equal(3.0 * low.MaxHeight, high.MaxHeight, 6);
        Assert.Equal(3.0 * low.HighestWithin(5.5, 2.5, 4), high.HighestWithin(5.5, 2.5, 4), 6);
        Assert.True(low.MinHeight < 0);
        Assert.True(low.HighestWithin(5.5, 2.5, 4) >= low.HeightAt(5.5, 2.5));
    }

    /// <summary>A thin ridge, one grid cell wide, is not jumped over.</summary>
    /// <remarks>
    /// <para>Purpose: Fixed steps could skip a ridge, but the grid walk cannot. A shallow ray that passes the ridge's crest line must hit it.</para>
    /// <para>When to use: Run after a change to the ray cast.</para>
    /// <para>Expected outcome: Every ray from the west at several heights below the crest hits the ridge, and one above misses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThinRidgeIsNotMissed()
    {
        var ground = new DrawnGround(GroundFactory.Surface(Frame(), (column, _) => column == 32 ? 200 : 0), 1.0);
        double crest = ground.MaxHeight;
        for (int i = 1; i <= 10; i++)
        {
            double origin = (crest * i / 11.0) + 0.5;
            GroundHit? hit = GroundRay.Cast(ground, new GroundRayStart(-31, origin, -3, 1, -0.0001, 0.05));
            Assert.NotNull(hit);
            Assert.InRange(hit.Value.X, -1.1, 1.1);
        }

        Assert.Null(GroundRay.Cast(ground, new GroundRayStart(-31, crest + 5, -3, 1, -0.0001, 0.05)));
    }

    /// <summary>Picking works on both sides of 180 degrees on a wrapping frame, and one world to the side.</summary>
    /// <remarks>
    /// <para>Purpose: A ray straight down at 179.9 and at -179.9 degrees picks the cell that the grid gives, also when the ray is shifted by a world width.</para>
    /// <para>When to use: Run after a change to the ray, the frame or the picker.</para>
    /// <para>Expected outcome: The grid's own cell for each point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PickingWorksAcrossTheAntimeridian()
    {
        SurfaceFrame frame = Frame(wraps: true) with { Rows = 48 };
        var cells = HexGrid.ResolutionZeroCells().SelectMany(cell => HexGrid.Children(cell, 1)).ToImmutableArray();
        MapSurface surface = GroundFactory.Surface(frame, (_, _) => 50, cells);
        var ground = new DrawnGround(surface, 1.0);
        var picker = new SurfacePicker(surface);
        foreach (double longitude in new[] { 179.9, -179.9, 179.99, -179.99 })
        {
            var point = new LatLng(12, longitude);
            WorldPoint world = frame.WorldAt(point);
            HexCell expected = HexGrid.CellAt(point, 1);
            foreach (double shift in new[] { 0.0, frame.WorldWidth, -frame.WorldWidth })
            {
                Assert.Equal(expected, picker.CellAt(ground, new GroundRayStart(world.X + shift, 500, world.Z, 0, -1, 0)));
            }

            Assert.Equal(expected, picker.CellAt(ground, new GroundRayStart(world.X - 120, 200, world.Z, 120, -175, 0)));
        }
    }

    /// <summary>A ray that misses the ground, or a cell that is not on the map, gives null.</summary>
    /// <remarks>
    /// <para>Purpose: The picker returns null for both.</para>
    /// <para>When to use: Run after a change to the picker.</para>
    /// <para>Expected outcome: Null in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PickerReturnsNullOffTheMap()
    {
        SurfaceFrame frame = Frame();
        HexCell only = HexGrid.CellAt(new LatLng(0, 0), 1);
        MapSurface surface = GroundFactory.Surface(frame, (_, _) => 0, [only]);
        var ground = new DrawnGround(surface, 1.0);
        var picker = new SurfacePicker(surface);
        Assert.Null(picker.CellAt(ground, new GroundRayStart(500, 100, 0, 0, -1, 0)));
        WorldPoint far = frame.WorldAt(new LatLng(60, 100));
        Assert.Null(picker.CellAt(ground, new GroundRayStart(far.X, 100, far.Z, 0, -1, 0)));
        WorldPoint near = frame.WorldAt(new LatLng(0, 0));
        Assert.Equal(only, picker.CellAt(ground, new GroundRayStart(near.X, 100, near.Z, 0, -1, 0)));
    }
}
