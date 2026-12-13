using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the colors and dots of the minimap.</summary>
/// <remarks>
/// <para>Purpose: The picture shows terrain, tint and fog, shaded by height, and the dots show the visible stacks.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MinimapPainterTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public MinimapPainterTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a small frame.</summary>
    /// <remarks>
    /// <para>Purpose: A 64 by 48 texel frame, so the picture is as large as the surface.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A non-wrapping frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="columns">The columns.</param>
    /// <param name="rows">The rows.</param>
    private static SurfaceFrame Frame(int columns = 64, int rows = 48) => new()
    {
        Projection = new MillerProjection(),
        West = -Math.PI,
        North = 1.0,
        TexelSize = 2.0 * Math.PI / columns,
        Columns = columns,
        Rows = rows,
        UnitsPerPlane = columns / (2.0 * Math.PI),
        UnitsPerMeter = 0.5,
        Wraps = false,
    };

    /// <summary>Makes a surface whose left half is the first cell and whose right half is the second.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test compare two cells in one picture.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A surface. The left column is number 0, which belongs to no cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The two cells.</param>
    /// <param name="meters">Gives the height of a texel.</param>
    private static MapSurface Surface(ImmutableArray<HexCell> cells, Func<int, int, double> meters)
    {
        SurfaceFrame frame = Frame();
        MapSurface flat = GroundFactory.Surface(frame, meters, cells);
        byte[] numbers = new byte[frame.Columns * frame.Rows * 2];
        for (int row = 0; row < frame.Rows; row++)
        {
            for (int column = 1; column < frame.Columns; column++)
            {
                numbers[((row * frame.Columns) + column) * 2] = (byte)(column < frame.Columns / 2 ? 1 : 2);
            }
        }

        return new MapSurface(frame, flat.Heights, new byte[numbers.Length], numbers, cells);
    }

    /// <summary>Reads a pixel of a picture.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The three color bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="image">The picture.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    private static (int R, int G, int B) Pixel(MinimapImage image, int x, int y)
    {
        int at = ((y * image.Width) + x) * 4;
        return (image.Rgba[at], image.Rgba[at + 1], image.Rgba[at + 2]);
    }

    /// <summary>Makes the board of seat 1 of an opening match.</summary>
    /// <remarks>
    /// <para>Purpose: A real board, with or without fog.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="fog">Whether fog of war is on.</param>
    private static MapBoard BoardOf(GameMap map, bool fog)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view, new SeatId(1));
    }

    /// <summary>The picture is as large as its surface when that is small, and 276 on the longer side otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: The panel's size follows from it.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: 64 by 48, and 276 by 138.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePictureIsAtMostTwoHundredAndSeventySixOnItsLongerSide()
    {
        Assert.Equal((64, 48), MinimapPainter.SizeOf(Frame()));
        Assert.Equal((276, 138), MinimapPainter.SizeOf(Frame(1000, 500)));
    }

    /// <summary>A flat texel shows the neutral land, whatever cell it belongs to, and none is dim.</summary>
    /// <remarks>
    /// <para>Purpose: The picture is the base map: it holds no terrain class, so it never shows what a seat has not explored.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The same neutral land color for a texel of a cell and for a texel of no cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTexelIsNeutralLandWhateverItsCell()
    {
        GameMap map = _maps.Map("western_europe");
        HexCell[] cells = [.. map.Hexes.Keys.Take(2)];

        MinimapImage image = MinimapPainter.Paint(Surface([.. cells], (_, _) => 100.0));

        RgbColor land = TerrainPalette.Unexplored;
        Assert.Equal((land.R, land.G, land.B), Pixel(image, 10, 20));
        Assert.Equal(Pixel(image, 10, 20), Pixel(image, 0, 20));
    }

    /// <summary>A slope that falls toward the south-east is lighter than flat ground.</summary>
    /// <remarks>
    /// <para>Purpose: The shading from heights makes the relief show.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: A rising slope is darker and a falling one lighter than flat ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SlopesShadeTheGround()
    {
        GameMap map = _maps.Map("western_europe");
        HexCell[] cells = [.. map.Hexes.Keys.Take(2)];

        int flat = Pixel(MinimapPainter.Paint(Surface([.. cells], (_, _) => 500.0)), 10, 20).G;
        int rising = Pixel(MinimapPainter.Paint(Surface([.. cells], (column, row) => 500.0 + (30.0 * (column + row)))), 10, 20).G;
        int falling = Pixel(MinimapPainter.Paint(Surface([.. cells], (column, row) => 500.0 - (30.0 * (column + row)))), 10, 20).G;

        Assert.True(rising > flat);
        Assert.True(falling < flat);
    }

    /// <summary>A pile makes a dot in its owner's map color, and the middle of the world is the middle of the picture.</summary>
    /// <remarks>
    /// <para>Purpose: Dots and the camera's outline use the same pixel mapping.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: One dot for each pile, and the middle point at half the size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DotsFollowThePilesAndTheMiddleIsTheMiddle()
    {
        GameMap map = _maps.Map("western_europe");
        MapBoard board = BoardOf(map, false);
        SurfaceFrame frame = Frame();

        ImmutableArray<MinimapDot> dots = MinimapPainter.Dots(board, frame);

        Assert.Equal(board.Piles.Length, dots.Length);
        Assert.Equal(SeatPalettes.Of(board.Piles[0].TopOwner).Map, dots[0].Color);
        Assert.Equal((32.0, 24.0), MinimapPainter.ToPixel(frame, 0.0, 0.0, 64, 48));
    }
}
