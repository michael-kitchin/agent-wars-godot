using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Surface;

/// <summary>Where the hints of a hex stand.</summary>
/// <remarks>
/// <para>Purpose: The trees, dunes, rocks, grass tufts, ice floes and reeds of a hex, at positions from a small hash of the cell's text, the hint's kind and its number, so a hex looks the same every time. The trees use the hash text of the first version, "{cell}:{index}:{axis}", so they stay where they were. It uses neither <c>Random.Shared</c> nor <c>string.GetHashCode</c>, which changes between runs. Points in another cell, near the poles or under the hex's coin are left out, and so is a spot whose model would reach over water. Axes 0 and 1 give the point, 2 the turn, 3 the size and 4 the shade. All the dunes of a hex face one wind direction, within 15 degrees.</para>
/// <para>When to use: When the map loads, for each hex that has hints.</para>
/// <para>Expected outcome: Equal results on two calls.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HintPlacement
{
    /// <summary>How far from a hex's piece a hint must stay: the circle that kept hints out from under the coins, kept so that no tree moves.</summary>
    public const double FreeRadius = 1.9;

    /// <summary>The spread of a hex's dunes around its wind direction, in radians.</summary>
    private const double WindSpread = 15.0 * Math.PI / 180.0;

    /// <summary>How much farther than its mesh a model is taken to reach, in texels of the surface.</summary>
    /// <remarks>
    /// <para>Purpose: The shader filters the coastline over a texel, so a model that only just clears the water texels would still touch the drawn water.</para>
    /// <para>When to use: By <see cref="IsDry"/>.</para>
    /// <para>Expected outcome: One texel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double ShoreMarginTexels = 1.0;

    /// <summary>The water share from which a texel counts as water.</summary>
    /// <remarks>
    /// <para>Purpose: Hints do not stand in water. It is the middle of the range over which the terrain draws the coast.</para>
    /// <para>When to use: By <see cref="IsDry"/>.</para>
    /// <para>Expected outcome: 128, half of 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int WaterLimit = 128;

    /// <summary>The water share from which a texel counts as water under a block or a heap of rubble.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain blends water into coast texels below half, and a block or heap on that blend reads as standing in water, so what is built keeps off them too.</para>
    /// <para>When to use: By <see cref="IsDry"/> for blocks and rubble, and by <see cref="IsWaterAt"/>.</para>
    /// <para>Expected outcome: 64, a quarter of 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BuiltWaterLimit = 64;

    /// <summary>Places the hints of one kind in one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment.</para>
    /// <para>When to use: For each hex and each of its kinds.</para>
    /// <para>Expected outcome: Up to the kind's count at the hex's level (<see cref="HintKinds.PerHex"/> times <see cref="HintStep.CountShare"/>) spots in column-home coordinates. A lower level's spots are the first spots of a higher one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for cell numbers and water.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="coin">The world position of the hex's coin, or null.</param>
    /// <param name="kind">The hint.</param>
    /// <param name="level">The hex's level (<see cref="TerrainLevels"/>), which sets how many to try to place and how large.</param>
    public static ImmutableArray<HintSpot> Place(MapSurface surface, HexCell cell, WorldPoint? coin, HintKind kind, HintLevel level)
    {
        SurfaceFrame frame = surface.Frame;
        LatLng center = HexGrid.Center(cell);
        ImmutableArray<LatLng> boundary = HexGrid.Boundary(cell);
        double spanLat = boundary.Max(corner => Math.Abs(corner.Latitude - center.Latitude));
        double spanLon = boundary.Max(corner => Math.Abs(Difference(corner.Longitude, center.Longitude)));
        string text = kind == HintKind.Tree ? cell.ToString() : $"{cell}:{kind}";
        double wind = Unit($"{cell}:wind", 0, 0) * Math.PI;
        (double low, double high) = HintKinds.SizeOf(kind);
        HintStep step = HintKinds.StepOf(kind, level);
        int count = (int)Math.Round(HintKinds.PerHex(kind) * step.CountShare);
        ImmutableArray<HintSpot>.Builder spots = ImmutableArray.CreateBuilder<HintSpot>();
        for (int index = 0; index < count; index++)
        {
            var point = new LatLng(center.Latitude + (((2.0 * Unit(text, index, 0)) - 1.0) * spanLat), center.Longitude + (((2.0 * Unit(text, index, 1)) - 1.0) * spanLon));
            if (Math.Abs(point.Latitude) >= frame.Projection.MaxAbsLatitude - 0.01)
            {
                continue;
            }

            TexelPoint texel = frame.TexelAt(point);
            int row = (int)Math.Floor(texel.Row);
            int column = (int)Math.Floor(texel.Column);
            column = frame.Wraps ? ((column % frame.Columns) + frame.Columns) % frame.Columns : column;
            if (row < 0 || row >= frame.Rows || column < 0 || column >= frame.Columns || surface.CellAt(column, row) != cell)
            {
                continue;
            }

            WorldPoint world = frame.WorldAt(point);
            if (coin is WorldPoint under && Math.Sqrt(Math.Pow(world.X - under.X, 2) + Math.Pow(world.Z - under.Z, 2)) < FreeRadius)
            {
                continue;
            }

            double yaw = kind == HintKind.Dune ? wind + (((2.0 * Unit(text, index, 2)) - 1.0) * WindSpread) : Unit(text, index, 2) * 2.0 * Math.PI;
            double size = low + (Unit(text, index, 3) * (high - low));
            if (IsDry(surface, world, yaw, size, kind))
            {
                spots.Add(new HintSpot(world, yaw, size, ((2.0 * Unit(text, index, 4)) - 1.0) * 0.08) { Height = step.HeightShare, Width = step.WidthShare });
            }
        }

        return spots.ToImmutable();
    }

    /// <summary>Places the block of one urban tactical cell.</summary>
    /// <remarks>
    /// <para>Purpose: A block stands at the middle of its tactical cell, with the turn, height and shade from the cell's hash.</para>
    /// <para>When to use: When the city cluster of a battle cell is placed. The world map chooses its blocks' places with <see cref="Board.UrbanSlots"/>.</para>
    /// <para>Expected outcome: One spot, or null when the cell's middle is off the map or a block or a heap there would reach over water. The level is not known here, so the block is taken at its widest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="tacticalCell">The tactical cell.</param>
    public static HintSpot? ForCell(MapSurface surface, HexCell tacticalCell)
    {
        SurfaceFrame frame = surface.Frame;
        LatLng center = HexGrid.Center(tacticalCell);
        if (Math.Abs(center.Latitude) >= frame.Projection.MaxAbsLatitude - 0.01)
        {
            return null;
        }

        WorldPoint world = frame.WorldAt(center);
        string text = $"{tacticalCell}:{HintKind.Block}";
        double yaw = Unit(text, 0, 2) * 2.0 * Math.PI;
        double widest = HintKinds.BlockWidth * HintKinds.StepOf(HintKind.Block, HintLevel.High).WidthShare;
        if (!IsDry(surface, world, yaw, widest, HintKind.Block) || !IsDry(surface, world, yaw, widest, HintKind.Rubble))
        {
            return null;
        }

        (double low, double high) = HintKinds.SizeOf(HintKind.Block);
        return new HintSpot(world, yaw, low + (Unit(text, 0, 3) * (high - low)), ((2.0 * Unit(text, 0, 4)) - 1.0) * 0.08);
    }

    /// <summary>Says whether a model stands clear of the water.</summary>
    /// <remarks>
    /// <para>Purpose: No part of a model may stand over water, and its middle alone does not say so. The middle and eight points of its outline, turned and scaled as the model is drawn and pushed out by a margin, are tested against the water texture that the terrain draws. A block and a heap of rubble take the stricter quarter share, and every other hint the half share.</para>
    /// <para>When to use: For each spot before it is kept.</para>
    /// <para>Expected outcome: False when any of the nine points is water or off the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="center">The model's middle.</param>
    /// <param name="yaw">The model's turn about the up axis, as the client turns it.</param>
    /// <param name="scale">The world units that one unit of the mesh covers on the ground.</param>
    /// <param name="kind">The model.</param>
    public static bool IsDry(MapSurface surface, WorldPoint center, double yaw, double scale, HintKind kind)
    {
        SurfaceFrame frame = surface.Frame;

        int limit = kind is HintKind.Block or HintKind.Rubble ? BuiltWaterLimit : WaterLimit;
        double texelWidth = frame.TexelSize * frame.UnitsPerPlane;
        TexelPoint middle = frame.TexelAtWorld(center.X, center.Z);
        if (!IsDryTexel(surface, middle.Column, middle.Row, limit))
        {
            return false;
        }

        ImmutableArray<double> reaches = HintFootprint.Reaches(kind);
        for (int step = 0; step < reaches.Length; step++)
        {
            double angle = step * Math.Tau / reaches.Length;
            double reach = (reaches[step] * scale) / texelWidth;

            // A turn about the up axis takes +X toward -Z, as the client's basis does.
            bool Dry(double away)
            {
                double x = Math.Cos(angle) * away;
                double z = Math.Sin(angle) * away;
                return IsDryTexel(surface, middle.Column + (x * Math.Cos(yaw)) + (z * Math.Sin(yaw)), middle.Row - (x * Math.Sin(yaw)) + (z * Math.Cos(yaw)), limit);
            }

            // What is built is also tested at its own outline: a narrow water under a corner can be dry again a margin farther out.
            if (!Dry(reach + ShoreMarginTexels) || (limit == BuiltWaterLimit && !Dry(reach)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Says whether a point lies on water by the test of what is built.</summary>
    /// <remarks>
    /// <para>Purpose: A flat rubble disk on a cell of water is left out, and the disk has no outline to test.</para>
    /// <para>When to use: By <see cref="Board.InfraMarks.IsWet"/>.</para>
    /// <para>Expected outcome: True from <see cref="BuiltWaterLimit"/> of water share up, and off the frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface, for water.</param>
    /// <param name="point">The point.</param>
    public static bool IsWaterAt(MapSurface surface, WorldPoint point)
    {
        TexelPoint texel = surface.Frame.TexelAtWorld(point.X, point.Z);
        return !IsDryTexel(surface, texel.Column, texel.Row, BuiltWaterLimit);
    }

    /// <summary>Says whether a texel position is on the frame and on land.</summary>
    /// <remarks>
    /// <para>Purpose: One point of <see cref="IsDry"/>.</para>
    /// <para>When to use: By <see cref="IsDry"/>.</para>
    /// <para>Expected outcome: False off the frame or in water. A frame that wraps takes any column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="surface">The surface.</param>
    /// <param name="column">The distance from the west edge, in texels.</param>
    /// <param name="row">The distance from the north edge, in texels.</param>
    /// <param name="limit">The water share from which the texel is water.</param>
    private static bool IsDryTexel(MapSurface surface, double column, double row, int limit)
    {
        SurfaceFrame frame = surface.Frame;
        int x = (int)Math.Floor(column);
        int y = (int)Math.Floor(row);
        x = frame.Wraps ? ((x % frame.Columns) + frame.Columns) % frame.Columns : x;
        return x >= 0 && x < frame.Columns && y >= 0 && y < frame.Rows && surface.WaterAt(x, y) < limit;
    }

    /// <summary>Gives a heap its shape, its squash and its height, from the hash of its cell.</summary>
    /// <remarks>
    /// <para>Purpose: Heaps do not all look the same, and a heap looks the same every time.</para>
    /// <para>When to use: For each heap of rubble, on the world map and in a battle.</para>
    /// <para>Expected outcome: The spot with its <see cref="HintSpot.Variant"/> and stretches, and its height times a factor in <see cref="HintKinds.RubbleRise"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null spot.</para>
    /// </remarks>
    /// <param name="heap">The heap.</param>
    /// <param name="cell">Its cell.</param>
    /// <param name="index">The heap's number in its cell.</param>
    public static HintSpot ShapeHeap(HintSpot heap, HexCell cell, int index)
    {
        ArgumentNullException.ThrowIfNull(heap);
        string text = $"{cell}:{HintKind.Rubble}";
        double Within((double Low, double High) range, int axis) => range.Low + (Unit(text, index, axis) * (range.High - range.Low));
        return heap with
        {
            Variant = Math.Min((int)(Unit(text, index, 5) * HintMeshData.RubbleVariants), HintMeshData.RubbleVariants - 1),
            StretchX = Within(HintKinds.RubbleStretch, 6),
            StretchZ = Within(HintKinds.RubbleStretch, 7),
            Height = heap.Height * Within(HintKinds.RubbleRise, 8),
        };
    }

    /// <summary>Gives a number from 0 up to 1 from the cell's text, the hint's number and an axis.</summary>
    /// <remarks>
    /// <para>Purpose: FNV-1a over the UTF-8 bytes followed by a finishing mix (the last bytes of FNV-1a alone leave the high bits correlated, which drew trees in lines), so that the answer is the same on every run and machine.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A value in [0, 1).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The cell's text.</param>
    /// <param name="index">The hint's number.</param>
    /// <param name="axis">0 for latitude, 1 for longitude, 2 for the turn, 3 for the size and 4 for the shade.</param>
    internal static double Unit(string text, int index, int axis)
    {
        ulong hash = 14695981039346656037UL;
        foreach (byte value in Encoding.UTF8.GetBytes($"{text}:{index}:{axis}"))
        {
            hash = (hash ^ value) * 1099511628211UL;
        }

        hash ^= hash >> 33;
        hash *= 0xff51afd7ed558ccdUL;
        hash ^= hash >> 33;
        hash *= 0xc4ceb9fe1a85ec53UL;
        hash ^= hash >> 33;
        return (hash >> 11) / (double)(1UL << 53);
    }

    /// <summary>Gives the short difference between two longitudes.</summary>
    /// <remarks>
    /// <para>Purpose: A corner across 180 degrees is near its center.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A value from -180 to 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first longitude.</param>
    /// <param name="b">The second longitude.</param>
    private static double Difference(double a, double b) => (a - b) - (360.0 * Math.Round((a - b) / 360.0));
}
