using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests where the hints of a hex stand.</summary>
/// <remarks>
/// <para>Purpose: The trees stay where the first version put them, the kinds differ, counts are kept, dunes share a wind and placement repeats.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HintPlacementTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public HintPlacementTests(MapFixture maps) => _maps = maps;

    /// <summary>The first tree of five forest hexes on each map is where the first version put it, or the next dry one.</summary>
    /// <remarks>
    /// <para>Purpose: The numbers were taken from a run of the first version of the placement, before it was replaced. Trees that reach over water are left out, so some counts are lower, and one hex lost its first tree.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Equal within 1e-9, with the same count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TreesStayWhereTheyWere()
    {
        (string Map, string Cell, double X, double Z, int Count)[] expected =
        [
            ("western_europe", "831849fffffffff", -35.201527740873686, 40.14799516767201, 24),
            ("western_europe", "83184bfffffffff", -44.117910475363956, 46.36236039367766, 17),
            ("western_europe", "83184dfffffffff", -33.76154935398261, 33.72880965920054, 20),
            ("western_europe", "831e10fffffffff", 70.44160457393723, 17.404327997701905, 24),
            ("western_europe", "831e12fffffffff", 57.82626093304601, 27.099126225852448, 32),
            ("global", "8104bffffffffff", 193.25594662980006, -108.99343253835879, 30),
            ("global", "8105bffffffffff", 156.78886268884435, -104.70657632220997, 24),
            ("global", "8108fffffffffff", 29.572530082182481, -107.02091521696168, 21),
            ("global", "810a3ffffffffff", 111.89085463208318, -107.292324258835, 26),
            ("global", "810abffffffffff", 138.06593065391147, -89.90488417376802, 24),
        ];
        foreach ((string map, string cell, double x, double z, int count) in expected)
        {
            var spots = HintPlacement.Place(_maps.MillerSurface(map), HexCell.Parse(cell), null, HintKind.Tree, HintLevel.Medium);
            Assert.Equal(count, spots.Length);
            Assert.Equal(x, spots[0].Point.X, 9);
            Assert.Equal(z, spots[0].Point.Z, 9);
        }
    }

    /// <summary>Every kind of a desert hex stays in the hex, is repeatable and differs from the others.</summary>
    /// <remarks>
    /// <para>Purpose: Spots are on land inside the hex, outside the coin's circle, at most the count, equal on a second call, and dunes and rocks do not share points. The dunes of a hex face one wind, within 15 degrees.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: All hold for every desert hex of the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DesertHintsAreRepeatableAndDistinct()
    {
        var map = _maps.Map("global");
        MapSurface surface = _maps.MillerSurface("global");
        SurfaceFrame frame = surface.Frame;
        int checkedHexes = 0;
        foreach (HexCell cell in map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Desert).Select(hex => hex.Cell).Take(25))
        {
            WorldPoint coin = frame.WorldAt(HexGrid.Center(cell));
            var dunes = HintPlacement.Place(surface, cell, coin, HintKind.Dune, HintLevel.Medium);
            var rocks = HintPlacement.Place(surface, cell, coin, HintKind.Rock, HintLevel.Medium);
            Assert.Equal(dunes, HintPlacement.Place(surface, cell, coin, HintKind.Dune, HintLevel.Medium));
            Assert.InRange(dunes.Length, 0, 6);
            Assert.InRange(rocks.Length, 0, 5);
            Assert.DoesNotContain(dunes, dune => rocks.Any(rock => rock.Point == dune.Point));
            foreach (HintSpot spot in dunes.Concat(rocks))
            {
                Assert.True(Math.Sqrt(Math.Pow(spot.Point.X - coin.X, 2) + Math.Pow(spot.Point.Z - coin.Z, 2)) >= HintPlacement.FreeRadius);
                Assert.InRange(spot.Shade, -0.08, 0.08);
            }

            if (dunes.Length > 1)
            {
                double first = dunes[0].Yaw;
                Assert.All(dunes, dune => Assert.True(Math.Abs(dune.Yaw - first) <= 30.0 * Math.PI / 180.0 + 1e-9));
            }

            checkedHexes++;
        }

        Assert.True(checkedHexes > 5);
    }

    /// <summary>A level only adds trees after the lower level's, at the counts of the hint table.</summary>
    /// <remarks>
    /// <para>Purpose: The trees of a forest keep their places when its level changes, so a level adds or drops spots from the end of one sequence.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: At most 28, 40 and 52 trees, and the low spots start the medium ones, which start the high ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALevelAddsTreesAfterTheLowerLevels()
    {
        MapSurface surface = _maps.MillerSurface("western_europe");
        foreach (string id in new[] { "831849fffffffff", "831e12fffffffff" })
        {
            HexCell cell = HexCell.Parse(id);
            WorldPoint[] low = [.. HintPlacement.Place(surface, cell, null, HintKind.Tree, HintLevel.Low).Select(spot => spot.Point)];
            WorldPoint[] medium = [.. HintPlacement.Place(surface, cell, null, HintKind.Tree, HintLevel.Medium).Select(spot => spot.Point)];
            WorldPoint[] high = [.. HintPlacement.Place(surface, cell, null, HintKind.Tree, HintLevel.High).Select(spot => spot.Point)];

            Assert.InRange(low.Length, 1, 28);
            Assert.InRange(medium.Length, low.Length, 40);
            Assert.InRange(high.Length, medium.Length, 52);
            Assert.True(high.Length > low.Length);
            Assert.Equal(low, medium[..low.Length]);
            Assert.Equal(medium, high[..medium.Length]);
        }
    }

    /// <summary>A world position and its latitude and longitude name the same texel.</summary>
    /// <remarks>
    /// <para>Purpose: The water test reads texels from world offsets without a latitude and longitude on the way.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Equal on a world frame and on a battle frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWorldPositionNamesTheSameTexelAsItsLatitudeAndLongitude()
    {
        HexCell hex = HexCell.Parse("831849fffffffff");
        SurfaceFrame battle = SurfaceFrames.ForBattle([.. HexGrid.Disk(hex, 1)], HexGrid.Center(hex), 3);
        foreach (SurfaceFrame frame in new[] { _maps.MillerSurface("global").Frame, battle })
        {
            foreach ((double x, double z) in new[] { (0.0, 0.0), (7.3, -4.1), (-11.0, 9.5) })
            {
                TexelPoint direct = frame.TexelAtWorld(x, z);
                TexelPoint around = frame.TexelAt(frame.LatLngAtWorld(x, z));
                Assert.Equal(around.Column, direct.Column, 6);
                Assert.Equal(around.Row, direct.Row, 6);
            }
        }
    }

    /// <summary>A dune reaches half its size along itself and 0.19 of it across.</summary>
    /// <remarks>
    /// <para>Purpose: The reaches come from the mesh.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 0.5 and 0.19.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADuneReachesFartherAlongThanAcross()
    {
        ImmutableArray<double> reaches = HintFootprint.Reaches(HintKind.Dune);

        Assert.Equal(HintFootprint.Directions, reaches.Length);
        Assert.Equal(0.5, reaches[0], 9);
        Assert.Equal(0.19, reaches[2], 9);
    }

    /// <summary>A model whose end lies on water is not dry, although its middle is.</summary>
    /// <remarks>
    /// <para>Purpose: The turn is the client's, counterclockwise seen from above.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A dune reaching a strip of water is wet and the same dune turned along the strip is dry. A dune turned toward the north-east reaches water there, and one turned toward the south-east does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelReachingWaterIsNotDry()
    {
        // A frame whose texels are one world unit wide, with the origin between texels 31 and 32 across and 23 and 24 down.
        var frame = new SurfaceFrame
        {
            Projection = new MillerProjection(),
            West = -Math.PI,
            North = 1.0,
            TexelSize = 2.0 * Math.PI / 64.0,
            Columns = 64,
            Rows = 48,
            UnitsPerPlane = 64.0 / (2.0 * Math.PI),
            UnitsPerMeter = 0.5,
            Wraps = false,
        };
        MapSurface strip = GroundFactory.Surface(frame, (_, _) => 0.0, water: (column, _) => column >= 40);
        MapSurface corner = GroundFactory.Surface(frame, (_, _) => 0.0, water: (column, row) => column >= 40 && row < 24);
        var near = new WorldPoint(4.0, 0.0);
        var south = new WorldPoint(4.0, 0.5);

        Assert.False(HintPlacement.IsDry(strip, near, 0.0, 6.0, HintKind.Dune));
        Assert.True(HintPlacement.IsDry(strip, near, Math.PI / 2.0, 6.0, HintKind.Dune));
        Assert.False(HintPlacement.IsDry(corner, south, Math.PI / 4.0, 10.0, HintKind.Dune));
        Assert.True(HintPlacement.IsDry(corner, south, -Math.PI / 4.0, 10.0, HintKind.Dune));
        Assert.False(HintPlacement.IsDry(strip, new WorldPoint(31.5, 0.0), 0.0, 6.0, HintKind.Dune));
    }

    /// <summary>No part of a placed model stands on water.</summary>
    /// <remarks>
    /// <para>Purpose: The map that showed dunes lying on a lake. Each corner of each model's mesh, turned, scaled and placed as the client does it, lies on land.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: No wet corner on any hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoModelStandsOnWater()
    {
        const string mapId = "libya_egypt_sudan";
        MapSurface surface = _maps.MillerSurface(mapId);
        int spots = 0;
        List<string> wet = [];
        foreach (var hex in _maps.Map(mapId).Hexes.Values.OrderBy(hex => hex.Cell))
        {
            foreach ((HintKind kind, _) in HintKinds.For(hex.Terrain))
            {
                foreach (HintSpot spot in HintPlacement.Place(surface, hex.Cell, null, kind, HintLevel.High))
                {
                    spots++;
                    if (ModelCorners.WaterUnder(surface, spot, spot.Scale, Corners(kind)).Any(share => share >= 128))
                    {
                        wet.Add($"{hex.Cell} {kind}");
                    }
                }
            }
        }

        Assert.True(spots > 0);
        Assert.Empty(wet);
    }

    /// <summary>A block or a heap keeps off a coast texel under half water, where a tree still stands.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain blends water into coast texels below half, so what is built takes the stricter quarter share.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A block and a heap that reach a texel of share 80 are not dry, a tree there is, and water starts at a share of 64.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BlocksAndHeapsTakeAStricterShore()
    {
        SurfaceFrame frame = new()
        {
            Projection = new MillerProjection(),
            West = -0.128,
            North = 0.128,
            TexelSize = 0.001,
            Columns = 256,
            Rows = 256,
            UnitsPerPlane = 1000.0,
            UnitsPerMeter = 0.5,
            Wraps = false,
        };
        MapSurface Shore(int share) => GroundFactory.Surface(frame, (_, _) => 0.0, water: (column, _) => column >= 131, waterShare: (byte)share);
        MapSurface surface = Shore(80);
        WorldPoint middle = frame.WorldAt(new LatLng(0.0, 0.0));

        Assert.False(HintPlacement.IsDry(surface, middle, 0.0, 6.0, HintKind.Block));
        Assert.False(HintPlacement.IsDry(surface, middle, 0.0, 6.0, HintKind.Rubble));
        Assert.True(HintPlacement.IsDry(surface, middle, 0.0, 6.0, HintKind.Tree));
        WorldPoint offshore = frame.WorldAt(new LatLng(0.0, 0.5));
        Assert.True(HintPlacement.IsWaterAt(Shore(64), offshore));
        Assert.False(HintPlacement.IsWaterAt(Shore(63), offshore));
    }

    /// <summary>Gives the corners of a kind's mesh, or a ring as wide as it for a plant.</summary>
    /// <remarks>
    /// <para>Purpose: The outline that the test above checks.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: Points in the mesh's own units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    private static IEnumerable<HintPoint> Corners(HintKind kind) => HintKinds.ShadesSides(kind)
        ? HintMeshData.Of(kind)
        : Enumerable.Range(0, 16).Select(step => new HintPoint(Math.Cos(step * Math.Tau / 16) * HintFootprint.Reaches(kind)[0], 0, Math.Sin(step * Math.Tau / 16) * HintFootprint.Reaches(kind)[0]));
}
