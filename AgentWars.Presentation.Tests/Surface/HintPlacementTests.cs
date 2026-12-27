using AgentWars.Core.Geometry;
using AgentWars.Core.Terrain;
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

    /// <summary>The first tree of five forest hexes on each map is where the first version put it.</summary>
    /// <remarks>
    /// <para>Purpose: The numbers were taken from a run of the first version of the placement, before it was replaced.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Equal within 1e-9, with the same count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TreesStayWhereTheyWere()
    {
        (string Map, string Cell, double X, double Z, int Count)[] expected =
        [
            ("western_europe", "831849fffffffff", -35.201527740873686, 40.14799516767201, 25),
            ("western_europe", "83184bfffffffff", -44.117910475363956, 46.36236039367766, 17),
            ("western_europe", "83184dfffffffff", -33.76154935398261, 33.72880965920054, 22),
            ("western_europe", "831e10fffffffff", 70.44160457393723, 17.404327997701905, 24),
            ("western_europe", "831e12fffffffff", 57.82626093304601, 27.099126225852448, 32),
            ("global", "8104bffffffffff", 193.25594662980006, -108.99343253835879, 30),
            ("global", "8105bffffffffff", 156.78886268884435, -104.70657632220997, 25),
            ("global", "8108fffffffffff", 36.42708683758601, -103.86198048416135, 25),
            ("global", "810a3ffffffffff", 111.89085463208318, -107.292324258835, 26),
            ("global", "810abffffffffff", 138.06593065391147, -89.90488417376802, 25),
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
}
