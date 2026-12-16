using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests where the stem of a coin stands.</summary>
/// <remarks>
/// <para>Purpose: The stem's foot must lie in the coin's own hex and on the drawn ground, at every camera turn and both reliefs, on every hex of both maps.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class TokenStemTests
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
    public TokenStemTests(MapFixture maps) => _maps = maps;

    /// <summary>The foot lies in the coin's own hex and on the ground, and the stem is not too short.</summary>
    /// <remarks>
    /// <para>Purpose: A stem that lands in the next hex would suggest the unit is there. Hexes beyond 84 degrees of latitude are left out, as <see cref="TokenVisibilityTests"/> does.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No failures over every hex at 12 rotations and both reliefs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    [Theory]
    [InlineData("western_europe")]
    [InlineData("global")]
    public void TheFootLiesInTheCoinsHexOnTheGround(string mapId)
    {
        GameMap map = _maps.Map(mapId);
        MapSurface surface = _maps.MillerSurface(mapId);
        var baseGround = new DrawnGround(surface, 1.0);
        int resolution = map.Profile.Resolutions.Strategic;
        List<string> failures = [];
        int checkedCells = 0;
        foreach (ReliefExaggeration setting in new[] { ReliefExaggeration.Default, ReliefExaggeration.High })
        {
            DrawnGround ground = baseGround.WithExaggeration(ExaggerationTable.Factor(setting, resolution, battle: false));
            foreach (HexCell cell in surface.Cells)
            {
                LatLng center = HexGrid.Center(cell);
                if (Math.Abs(center.Latitude) > 84.0)
                {
                    continue;
                }

                WorldPoint at = surface.Frame.WorldAt(center);
                checkedCells++;
                for (int turn = 0; turn < 12; turn++)
                {
                    TokenStemPlace stem = TokenStem.Of(ground, at.X, at.Z, turn * 30.0);
                    HexCell under = HexGrid.CellAt(surface.Frame.LatLngAtWorld(stem.X, stem.Z), resolution);
                    string problem = under != cell ? "the foot is in another hex"
                        : Math.Abs(stem.FootHeight - ground.HeightAt(stem.X, stem.Z)) > 1e-9 ? "the foot is off the ground"
                        : stem.Length < TokenStem.MinLength - 1e-9 ? "the stem is too short"
                        : string.Empty;
                    if (problem.Length > 0)
                    {
                        failures.Add($"{cell} {setting} turn {turn * 30}: {problem}");
                    }
                }
            }
        }

        Assert.True(checkedCells > 0, "No hex was checked.");
        Assert.Empty(failures.Take(10));
    }

    /// <summary>The stem stands toward the camera and below the coin.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the geometry on flat ground at a camera looking north (rotation 0), where toward the camera is south (+Z).</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A foot 2.4 units south of the coin, and a top 1.68 below the coin's middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStemStandsTowardTheCameraBelowTheCoin()
    {
        var ground = new DrawnGround(_maps.MillerSurface("western_europe"), 0.0);
        TokenStemPlace north = TokenStem.Of(ground, 0.0, 0.0, 0.0);
        Assert.Equal(0.0, north.X, 6);
        Assert.Equal(2.4, north.Z, 6);
        double middle = TokenPlacement.UndersideHeight(ground, 0.0, 0.0) + (0.35 / 2.0 * (3.0 / 1.6));
        Assert.Equal(Math.Max(middle - (0.56 * 3.0), north.FootHeight + 0.1), north.TopHeight, 6);
        TokenStemPlace east = TokenStem.Of(ground, 0.0, 0.0, 90.0);
        Assert.Equal(2.4, east.X, 6);
        Assert.Equal(0.0, east.Z, 6);
    }

    /// <summary>A lift lengthens the stem by exactly the lift.</summary>
    /// <remarks>
    /// <para>Purpose: A lifted coin must keep its stem, with the foot where it was.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same ground point and foot, and a top higher by the lift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALiftLengthensTheStemByTheLift()
    {
        var ground = new DrawnGround(_maps.MillerSurface("western_europe"), 1.0);
        TokenStemPlace rest = TokenStem.Of(ground, 10.0, 20.0, 30.0);
        TokenStemPlace lifted = TokenStem.Of(ground, 10.0, 20.0, 30.0, 0.6);
        Assert.Equal(rest.X, lifted.X, 9);
        Assert.Equal(rest.Z, lifted.Z, 9);
        Assert.Equal(rest.FootHeight, lifted.FootHeight, 9);
        Assert.Equal(rest.Length + 0.6, lifted.Length, 9);
        Assert.Equal(rest.TopHeight, TokenStem.Of(ground, 10.0, 20.0, 30.0, 0.0).TopHeight, 9);
    }

    /// <summary>Checks the middle of a coin that chips and stems share.</summary>
    /// <remarks>
    /// <para>Purpose: A chip hangs under a coin, so it must take the coin's height from the same place as the stem.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The underside plus half the drawn thickness, 0.35 / 2 at 3 / 1.6 of the sample size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheMiddleOfACoinIsItsUndersideAndHalfItsDrawnThickness()
    {
        var ground = new DrawnGround(_maps.MillerSurface("western_europe"), 0.0);
        double expected = TokenPlacement.UndersideHeight(ground, 0.0, 0.0) + (0.35 / 2.0 * (3.0 / 1.6));
        Assert.Equal(expected, TokenStem.MiddleHeight(ground, 0.0, 0.0), 9);
    }
}
