using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Paints the minimap's picture and places its dots.</summary>
/// <remarks>
/// <para>Purpose: Draws the whole map from straight above in the colors of the main map: terrain, the controller's tint, sea and fog, with simple shading from the heights. It holds no engine type, so it can run on any thread.</para>
/// <para>When to use: When a view changes territory or fog, and for the dots of every view.</para>
/// <para>Expected outcome: A picture whose longer side is at most <see cref="LongSide"/> pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MinimapPainter
{
    /// <summary>The length of the picture's longer side, in pixels.</summary>
    public const int LongSide = 240;

    /// <summary>The color of open water, as on the main map.</summary>
    private static readonly (double R, double G, double B) Sea = (0.025 * 255.0, 0.13 * 255.0, 0.36 * 255.0);

    /// <summary>The color that fog is mixed toward, as on the main map.</summary>
    private static readonly (double R, double G, double B) FogGray = (0.35 * 255.0, 0.37 * 255.0, 0.40 * 255.0);

    /// <summary>How many meters of height difference across a step shift the shade by one.</summary>
    private const double MetersPerShade = 600.0;

    /// <summary>The most that shading changes a color.</summary>
    private const double MaxShade = 0.3;

    /// <summary>Paints the picture of a board.</summary>
    /// <remarks>
    /// <para>Purpose: Each pixel looks up the cell number and height of the surface texel under it, takes the cell's look from the board, and shades it by the slope.</para>
    /// <para>When to use: On a worker thread, when a view changes territory or fog.</para>
    /// <para>Expected outcome: A picture. Texels that belong to no cell are gray.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="surface">The map's surface.</param>
    /// <param name="board">The board to paint.</param>
    public static MinimapImage Paint(MapSurface surface, MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(board);
        (int width, int height) = SizeOf(surface.Frame);
        CellLook[] looks = new CellLook[surface.Cells.Length + 1];
        for (int index = 0; index < surface.Cells.Length; index++)
        {
            looks[index + 1] = board.LookOf(surface.Cells[index], false);
        }

        int columns = surface.Frame.Columns;
        int rows = surface.Frame.Rows;
        int step = Math.Max(1, (int)Math.Round((double)columns / width));
        byte[] pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
        {
            int row = Math.Min(rows - 1, (int)((y + 0.5) * rows / height));
            for (int x = 0; x < width; x++)
            {
                int column = Math.Min(columns - 1, (int)((x + 0.5) * columns / width));
                (double r, double g, double b) = ColorAt(surface, looks, column, row, step);
                int at = ((y * width) + x) * 4;
                pixels[at] = ToByte(r);
                pixels[at + 1] = ToByte(g);
                pixels[at + 2] = ToByte(b);
                pixels[at + 3] = 255;
            }
        }

        return new MinimapImage(width, height, pixels);
    }

    /// <summary>Gives the dots of the visible stacks.</summary>
    /// <remarks>
    /// <para>Purpose: One dot for each pile on the board, in its owner's map color. A pile of mixed owners is gray. Last-seen markers get no dot.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: Dots in picture pixels.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="board">The board.</param>
    /// <param name="frame">The surface frame.</param>
    public static ImmutableArray<MinimapDot> Dots(MapBoard board, SurfaceFrame frame)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(frame);
        (int width, int height) = SizeOf(frame);
        ImmutableArray<MinimapDot>.Builder dots = ImmutableArray.CreateBuilder<MinimapDot>(board.Piles.Length);
        foreach (UnitPile pile in board.Piles)
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(pile.Cell));
            (double x, double y) = ToPixel(frame, at.X, at.Z, width, height);
            dots.Add(new MinimapDot(x, y, pile.IsMixed ? SeatPalettes.Neutral.Map : SeatPalettes.Of(pile.TopOwner).Map));
        }

        return dots.MoveToImmutable();
    }

    /// <summary>Gives the size of the picture for a frame.</summary>
    /// <remarks>
    /// <para>Purpose: The panel and the painter must agree on the picture's size and shape.</para>
    /// <para>When to use: By the painter and the panel.</para>
    /// <para>Expected outcome: The longer side is <see cref="LongSide"/>, or the frame's own size when it is smaller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    public static (int Width, int Height) SizeOf(SurfaceFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double scale = Math.Min(1.0, LongSide / (double)Math.Max(frame.Columns, frame.Rows));
        return (Math.Max(1, (int)Math.Round(frame.Columns * scale)), Math.Max(1, (int)Math.Round(frame.Rows * scale)));
    }

    /// <summary>Gives the picture pixel under a world point.</summary>
    /// <remarks>
    /// <para>Purpose: The camera's outline and the dots are drawn over the picture. World X runs east and world Z south, both from the middle of the map.</para>
    /// <para>When to use: For every point that the panel draws over the picture.</para>
    /// <para>Expected outcome: A point that may lie outside the picture, which is how a footprint that crosses the edge shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The surface frame.</param>
    /// <param name="x">The world X.</param>
    /// <param name="z">The world Z.</param>
    /// <param name="width">The picture's width.</param>
    /// <param name="height">The picture's height.</param>
    public static (double X, double Y) ToPixel(SurfaceFrame frame, double x, double z, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return (((x / frame.WorldWidth) + 0.5) * width, ((z / frame.WorldDepth) + 0.5) * height);
    }

    /// <summary>Gives the color of one picture pixel.</summary>
    /// <remarks>
    /// <para>Purpose: The main map's order: ground or water, the controller's tint, then fog. Land is shaded by the slope toward the north-west.</para>
    /// <para>When to use: By <see cref="Paint"/>.</para>
    /// <para>Expected outcome: A color with components from 0 to 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="looks">The look of each cell, by cell number.</param>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    /// <param name="step">How many texels one picture pixel covers.</param>
    private static (double R, double G, double B) ColorAt(MapSurface surface, CellLook[] looks, int column, int row, int step)
    {
        int number = surface.CellNumberAt(column, row);
        if (number == 0)
        {
            RgbColor off = TerrainPalette.OffMap;
            return (off.R * 0.7, off.G * 0.7, off.B * 0.7);
        }

        CellLook look = looks[number];
        double water = surface.WaterAt(column, row) / 255.0;
        (double r, double g, double b) = (look.Ground.R, look.Ground.G, look.Ground.B);
        (r, g, b) = Mix((r, g, b), Sea, water);
        if (look.Tint > 0.0)
        {
            (r, g, b) = Mix((r, g, b), (look.Side.R, look.Side.G, look.Side.B), look.Tint);
        }

        double shade = Shade(surface, column, row, step) * (1.0 - water);
        (r, g, b) = (r * (1.0 + shade), g * (1.0 + shade), b * (1.0 + shade));
        if (look.Fogged)
        {
            (double fr, double fg, double fb) = Mix((r, g, b), FogGray, 0.3);
            (r, g, b) = (fr * 0.62, fg * 0.62, fb * 0.62);
        }

        return (r, g, b);
    }

    /// <summary>Gives how much lighter or darker the slope makes a pixel.</summary>
    /// <remarks>
    /// <para>Purpose: A slope that rises toward the north-west, where the light comes from, is darker, and one that falls away is lighter.</para>
    /// <para>When to use: By <see cref="ColorAt"/>.</para>
    /// <para>Expected outcome: A number from -0.3 to 0.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="column">The texel column.</param>
    /// <param name="row">The texel row.</param>
    /// <param name="step">The distance to look to each side, in texels.</param>
    private static double Shade(MapSurface surface, int column, int row, int step)
    {
        int lastColumn = surface.Frame.Columns - 1;
        int lastRow = surface.Frame.Rows - 1;
        int northWest = surface.MetersAt(Math.Max(0, column - step), Math.Max(0, row - step));
        int southEast = surface.MetersAt(Math.Min(lastColumn, column + step), Math.Min(lastRow, row + step));
        return Math.Clamp((southEast - northWest) / (MetersPerShade * step), -MaxShade, MaxShade);
    }

    /// <summary>Mixes two colors.</summary>
    /// <remarks>
    /// <para>Purpose: A linear mix as in the main map's shader.</para>
    /// <para>When to use: By <see cref="ColorAt"/>.</para>
    /// <para>Expected outcome: The first color at 0 and the second at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">The first color.</param>
    /// <param name="to">The second color.</param>
    /// <param name="amount">How much of the second.</param>
    private static (double R, double G, double B) Mix((double R, double G, double B) from, (double R, double G, double B) to, double amount) =>
        (from.R + ((to.R - from.R) * amount), from.G + ((to.G - from.G) * amount), from.B + ((to.B - from.B) * amount));

    /// <summary>Rounds a color component into a byte.</summary>
    /// <remarks>
    /// <para>Purpose: Shading can push a component past the ends.</para>
    /// <para>When to use: By <see cref="Paint"/>.</para>
    /// <para>Expected outcome: A byte.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The component.</param>
    private static byte ToByte(double value) => (byte)Math.Clamp((int)Math.Round(value), 0, 255);
}
