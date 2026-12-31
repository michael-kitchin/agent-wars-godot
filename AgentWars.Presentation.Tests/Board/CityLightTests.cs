using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Which blocks carry clearance lights, and how the lights pulse, color and fade.</summary>
[Collection(LoadedMapsGroup.Name)]
public sealed class CityLightTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The shared maps.</param>
    public CityLightTests(MapFixture maps) => _maps = maps;

    /// <summary>The pulse, halo, range and color rules.</summary>
    [Fact]
    public void TheLookFollowsItsNumbers()
    {
        Assert.Equal(0.12, CityLightLook.Brightness(0.0, 5.0, 0.0), 9);
        Assert.Equal(1.0, CityLightLook.Brightness(2.5, 5.0, 0.0), 9);
        Assert.All(Enumerable.Range(0, 100), step => Assert.InRange(CityLightLook.Brightness(step / 20.0, 5.0, 0.3), 0.12 - 1e-9, 1.0 + 1e-9));
        Assert.Equal(0.20, CityLightLook.HaloSize(0.12), 9);
        Assert.Equal(0.46, CityLightLook.HaloSize(1.0), 9);
        Assert.Equal((1.0, 0.5, 0.0), (CityLightLook.Strength(7.0), CityLightLook.Strength(7.5), CityLightLook.Strength(8.0)));

        Assert.Equal(0.4 + 0.045 * 3.0, CityLightLook.HeightAboveGround(new CityLight(default, 0.0, 0.4, 0.0, 5.0, 0.0), 3.0), 9);

        RgbColor lit = CityLightLook.ColorOf(RgbColor.FromHex("115E59"));
        Assert.Equal(127.5, (Math.Max(lit.R, Math.Max(lit.G, lit.B)) + Math.Min(lit.R, Math.Min(lit.G, lit.B))) / 2.0, 0.6);
        Assert.True(lit.G > lit.B && lit.B > lit.R);
        RgbColor gray = CityLightLook.ColorFor(Owner.Neutral);
        Assert.True(gray.R == gray.G && gray.G == gray.B);
        Assert.Equal(gray, CityLightLook.ColorFor(null));
        Assert.NotEqual(gray, CityLightLook.ColorFor(Owner.Of(new SeatId(1))));
    }

    /// <summary>A hex lights its three tallest high blocks, one at most in a cell, moves a lost light on, and lights no town without a high block.</summary>
    [Fact]
    public void AHexLightsItsTallestHighBlocks()
    {
        GameMap map = _maps.Map("western_europe");
        UrbanSpots spots = UrbanSpots.Prepare(map, _maps.MillerSurface("western_europe"));
        HexCell[] hexes = [.. map.Hexes.Keys.Where(spots.Has).Order()];
        static bool IsStepped(HintSpot spot) => spot.Variant == HintMeshData.SteppedVariant;
        HexCell city = hexes.First(hex => spots.Standing(hex, 0).Count(IsStepped) >= 5);

        ImmutableArray<CityLight> lights = spots.Lights(city, 0);

        Assert.Equal(3, lights.Length);
        ImmutableArray<HexCell> cells = spots.FallenCells(city, int.MaxValue);
        double[] tallest =
        [
            .. spots.Standing(city, 0).Select((spot, index) => (Spot: spot, Cell: cells[index])).Where(block => IsStepped(block.Spot))
                .GroupBy(block => block.Cell).Select(cell => cell.Max(block => block.Spot.Scale * block.Spot.Height)).OrderDescending().Take(3),
        ];
        Assert.Equal(tallest, lights.Select(light => light.Top));
        Assert.All(lights, light => Assert.InRange(light.Period, 4.0, 6.0));
        Assert.Equal(lights, spots.Lights(city, 0));
        Assert.All(hexes.Where(hex => !spots.Standing(hex, 0).Any(IsStepped)), hex => Assert.Empty(spots.Lights(hex, 0)));
        Assert.All(Enumerable.Range(0, 40), lost => Assert.All(spots.Lights(city, lost), light =>
            Assert.Contains(spots.Standing(city, lost), block => block.Point.X == light.X && block.Point.Z == light.Z && IsStepped(block))));
    }

    /// <summary>A battle map lights at most three blocks, all of them high ones.</summary>
    [Fact]
    public void ABattleLightsAtMostThreeHighBlocks()
    {
        MapSurface surface = BattleSamples.LocalSurface();
        StreetLattice grid = StreetLattice.ForBattle(surface.Frame, BattleSamples.View(1));
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> Blocks(HintLevel level) => BattleSamples.Cells.Take(3).ToImmutableDictionary(cell => cell, cell => BattleCityCluster.Blocks(grid, cell, level, BattleCityCluster.Squares(surface, grid, cell, level)));
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> standing = Blocks(HintLevel.High);

        ImmutableArray<CityLight> lights = BattleCityCluster.Lights(standing);

        Assert.Equal(3, lights.Length);
        Assert.Equal(standing.Values.SelectMany(blocks => blocks).Where(block => block.Variant == HintMeshData.SteppedVariant).Select(block => block.Scale).OrderDescending().Take(3), lights.Select(light => light.Top));
        Assert.Empty(BattleCityCluster.Lights(Blocks(HintLevel.Low)));
    }
}
