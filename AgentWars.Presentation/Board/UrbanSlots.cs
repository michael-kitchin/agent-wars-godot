using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>One urban cell that may hold a block, with what the placement needs to know about its place.</summary>
/// <remarks>
/// <para>Purpose: The geometry of a cell, worked out once, so that <see cref="UrbanSlots.Choose"/> is a pure function of plain values.</para>
/// <para>When to use: Made by <see cref="UrbanSlots.SiteOf"/>, or by hand in a test.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The urban cell.</param>
/// <param name="Hex">The strategic hex that holds it.</param>
/// <param name="Center">The world point of the cell's middle.</param>
public sealed record SlotSite(HexCell Cell, HexCell Hex, WorldPoint Center)
{
    /// <summary>The side of the cell's block, in world units, already narrowed where cells are close.</summary>
    public required double Width { get; init; }

    /// <summary>The side of the block that the cell takes at its middle when no slot is clear, which is narrow enough to touch no other middle block at any turns (<see cref="UrbanSlots.FallbackShare"/>).</summary>
    public required double FallbackWidth { get; init; }

    /// <summary>The mean distance from the cell's middle to the middles of its edges, in world units.</summary>
    public required double Inradius { get; init; }

    /// <summary>Whether a neighbor lies outside the strategic hex, so that the block stays at the middle.</summary>
    public required bool Border { get; init; }

    /// <summary>The yaw of the hex's city turn (<see cref="CityTurn"/>), which every block of the hex takes.</summary>
    public required double CityTurn { get; init; }
}

/// <summary>A block's square on the ground.</summary>
/// <remarks>
/// <para>Purpose: What one block covers, turned as the client turns it.</para>
/// <para>When to use: By <see cref="UrbanSlots"/> and the tests of overlap.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Center">The middle.</param>
/// <param name="Yaw">The turn about the up axis, which takes +X toward -Z.</param>
/// <param name="Side">The side's length in world units.</param>
public readonly record struct SlotSquare(WorldPoint Center, double Yaw, double Side);

/// <summary>Where each urban block of a map stands: one of thirteen slots in its own cell, chosen by a hash, at its hex's city turn.</summary>
/// <remarks>
/// <para>Purpose: Blocks at the middle of their cells stood in a lattice. Each now takes the middle, one of six slots at a quarter of the inradius or one of six at half, at the city turn of its hex (<see cref="CityTurn"/>), in an order from a hash of the H3 text, so that no two blocks' squares overlap, within a hex or across hexes. A cell whose neighbors are outside its hex keeps the middle, so no block moves toward another hex. A cell that finds no clear candidate takes its middle at the city turn, which every cell holds in reserve until it chooses. The width is capped at <see cref="NearShare"/> of the distance to the nearest neighbor, and a fallback is capped at <see cref="FallbackShare"/> of it, at which fallbacks never overlap whatever their turns.</para>
/// <para>When to use: Once for a whole map, because cells of neighboring hexes can collide.</para>
/// <para>Expected outcome: The same squares for the same input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UrbanSlots
{
    /// <summary>The most of the distance to a cell's nearest neighbor that its block's side may take.</summary>
    public const double NearShare = 0.76;

    /// <summary>The most of that distance that a block at its cell's middle may take when no slot is clear: the square root of one half, at which two squares whose middles are that distance apart cannot overlap at any turns.</summary>
    public static readonly double FallbackShare = Math.Sqrt(0.5);

    /// <summary>The distance of the inner slots from the middle, as a share of the inradius.</summary>
    public const double InnerSlotShare = 0.25;

    /// <summary>The distance of the outer slots from the middle, as a share of the inradius.</summary>
    public const double OuterSlotShare = 0.5;

    /// <summary>The clear ground kept between two blocks that move, in world units.</summary>
    public const double SlotGap = 0.02;

    /// <summary>The number of slots of a cell: the middle, six inner and six outer.</summary>
    public const int Slots = 13;

    /// <summary>Gives the side of a block, narrowed where cells are close.</summary>
    /// <param name="full">The side of its level.</param>
    /// <param name="nearest">The distance from its cell's middle to the nearest neighbor's middle.</param>
    /// <returns>The smaller of <paramref name="full"/> and <see cref="NearShare"/> of <paramref name="nearest"/>.</returns>
    public static double Width(double full, double nearest) => Math.Min(full, NearShare * nearest);

    /// <summary>Works out the site of a cell of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the cell's neighbors and boundary into plain world values, on the side of the 180th meridian that the cell's middle is on.</para>
    /// <para>When to use: Once for each cell that may hold a block.</para>
    /// <para>Expected outcome: The site, with its width narrowed (<see cref="Width"/>).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The urban cell.</param>
    /// <param name="hex">The strategic hex that holds it.</param>
    /// <param name="full">The side of a block of the cell's level, in world units.</param>
    public static SlotSite SiteOf(SurfaceFrame frame, HexCell cell, HexCell hex, double full)
    {
        ArgumentNullException.ThrowIfNull(frame);
        double wrap = frame.Wraps ? frame.WorldWidth : 0.0;
        WorldPoint center = frame.WorldAt(HexGrid.Center(cell));
        double nearest = double.PositiveInfinity;
        bool border = false;
        foreach ((HexCell neighbor, double x, double z) in Neighbours(frame, cell, center))
        {
            nearest = Math.Min(nearest, Math.Sqrt((x * x) + (z * z)));
            border |= HexGrid.Parent(neighbor, hex.Resolution) != hex;
        }

        WorldPoint[] ring = [.. HexGrid.Boundary(cell).Select(point => frame.WorldAt(point))];
        double inradius = Enumerable.Range(0, ring.Length).Average(index =>
        {
            WorldPoint from = ring[index];
            WorldPoint to = ring[(index + 1) % ring.Length];
            double x = (Short(from.X - center.X, wrap) + Short(to.X - center.X, wrap)) / 2.0;
            double z = ((from.Z + to.Z) / 2.0) - center.Z;
            return Math.Sqrt((x * x) + (z * z));
        });

        return new SlotSite(cell, hex, center) { Width = Width(full, nearest), FallbackWidth = Math.Min(full, FallbackShare * nearest), Inradius = inradius, Border = border, CityTurn = Board.CityTurn.YawOf(hex, frame) };
    }

    /// <summary>Gives the distance from a cell's middle to the nearest neighbor's middle, which is the cell spacing of a map at that place.</summary>
    /// <remarks>
    /// <para>Purpose: The street grid and the blocks measure a map's cells the same way.</para>
    /// <para>When to use: When a size is a share of the cell spacing.</para>
    /// <para>Expected outcome: A distance in world units.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null frame.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The cell.</param>
    public static double Spacing(SurfaceFrame frame, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(frame);
        return Neighbours(frame, cell, frame.WorldAt(HexGrid.Center(cell))).Min(item => Math.Sqrt((item.X * item.X) + (item.Z * item.Z)));
    }

    /// <summary>Lists a cell's neighbors with their offsets from its middle, the short way round a world that wraps.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="center">The cell's middle.</param>
    private static IEnumerable<(HexCell Cell, double X, double Z)> Neighbours(SurfaceFrame frame, HexCell cell, WorldPoint center)
    {
        double wrap = frame.Wraps ? frame.WorldWidth : 0.0;
        return HexGrid.Disk(cell, 1).Where(other => other != cell).Select(other =>
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(other));
            return (other, Short(at.X - center.X, wrap), at.Z - center.Z);
        });
    }

    /// <summary>Says whether two blocks' squares overlap.</summary>
    /// <remarks>
    /// <para>Purpose: A separating-axis test on the four edge directions, on the squares and not on circles round them, which real cells are too small for.</para>
    /// <para>When to use: When a candidate is tried, and by tests.</para>
    /// <para>Expected outcome: True when no axis separates the squares. Touching is not overlapping.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="first">One square.</param>
    /// <param name="second">The other.</param>
    /// <param name="gap">The clear ground to keep between them, which widens both.</param>
    /// <param name="worldWidth">The width of a world that wraps, or 0.</param>
    public static bool Overlap(SlotSquare first, SlotSquare second, double gap, double worldWidth)
    {
        double x = Short(second.Center.X - first.Center.X, worldWidth);
        double z = second.Center.Z - first.Center.Z;
        double firstHalf = (first.Side + gap) / 2.0;
        double secondHalf = (second.Side + gap) / 2.0;
        foreach (double yaw in (ReadOnlySpan<double>)[first.Yaw, first.Yaw + (Math.PI / 2.0), second.Yaw, second.Yaw + (Math.PI / 2.0)])
        {
            double axisX = Math.Cos(yaw);
            double axisZ = -Math.Sin(yaw);
            double apart = Math.Abs((x * axisX) + (z * axisZ));
            double reach = (firstHalf * Spread(first.Yaw, yaw)) + (secondHalf * Spread(second.Yaw, yaw));
            if (apart >= reach - 1e-12)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Chooses the square of every site.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rules in the class comment to a whole map at once.</para>
    /// <para>When to use: Once, when the spots of a map are prepared.</para>
    /// <para>Expected outcome: A square for each cell that has a valid candidate or a valid fallback. A cell with neither has none.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="sites">The cells that may hold a block.</param>
    /// <param name="valid">Says whether a square is on land and clear of its hex's coin.</param>
    /// <param name="worldWidth">The width of a world that wraps, or 0.</param>
    public static ImmutableDictionary<HexCell, SlotSquare> Choose(IReadOnlyCollection<SlotSite> sites, Func<SlotSite, SlotSquare, bool> valid, double worldWidth)
    {
        ArgumentNullException.ThrowIfNull(sites);
        ArgumentNullException.ThrowIfNull(valid);
        var reserved = new Dictionary<HexCell, SlotSquare>();
        foreach (SlotSite site in sites)
        {
            var fallback = new SlotSquare(site.Center, site.CityTurn, site.FallbackWidth);
            if (valid(site, fallback))
            {
                reserved[site.Cell] = fallback;
            }
        }

        var taken = new Dictionary<HexCell, SlotSquare>();
        foreach (SlotSite site in sites.OrderBy(item => HintPlacement.Unit($"{item.Hex}:{item.Cell}:slot", 0, 0)).ThenBy(item => item.Cell))
        {
            bool held = reserved.Remove(site.Cell, out SlotSquare fallback);
            SlotSquare[] near = [.. HexGrid.Disk(site.Cell, 2).Where(cell => cell != site.Cell).SelectMany(cell => taken.TryGetValue(cell, out SlotSquare square) ? [square] : reserved.TryGetValue(cell, out square) ? [square] : Array.Empty<SlotSquare>())];
            SlotSquare? clear = Candidates(site, worldWidth)
                .Where(square => valid(site, square) && !near.Any(other => Overlap(square, other, SlotGap, worldWidth)))
                .Select(square => (SlotSquare?)square)
                .FirstOrDefault();
            if (clear is { } chosen)
            {
                taken[site.Cell] = chosen;
            }
            else if (held)
            {
                taken[site.Cell] = fallback;
            }
        }

        return taken.ToImmutableDictionary();
    }

    /// <summary>Lists a cell's candidates in the order that it tries them.</summary>
    /// <param name="site">The cell's site.</param>
    /// <param name="worldWidth">The width of a world that wraps, or 0.</param>
    private static IEnumerable<SlotSquare> Candidates(SlotSite site, double worldWidth)
    {
        double rings = HintPlacement.Unit($"{site.Cell}:slot", 0, 2) * 2.0 * Math.PI;
        IEnumerable<int> slots = site.Border ? [0] : Enumerable.Range(0, Slots).OrderBy(slot => HintPlacement.Unit($"{site.Cell}:slot", slot, 1)).ThenBy(slot => slot);
        foreach (int slot in slots)
        {
            yield return new SlotSquare(SlotPoint(site, slot, rings, worldWidth), site.CityTurn, site.Width);
        }
    }

    /// <summary>Gives the point of a slot, inside the world's own range of X.</summary>
    /// <param name="site">The cell's site.</param>
    /// <param name="slot">0 for the middle, 1 to 6 for the inner ring and 7 to 12 for the outer.</param>
    /// <param name="turn">The turn of the cell's rings.</param>
    /// <param name="worldWidth">The width of a world that wraps, or 0.</param>
    private static WorldPoint SlotPoint(SlotSite site, int slot, double turn, double worldWidth)
    {
        if (slot == 0)
        {
            return site.Center;
        }

        bool inner = slot <= 6;
        double angle = turn + (((slot - 1) % 6) * Math.PI / 3.0) + (inner ? Math.PI / 6.0 : 0.0);
        double reach = site.Inradius * (inner ? InnerSlotShare : OuterSlotShare);
        double x = site.Center.X + (Math.Cos(angle) * reach);
        x = worldWidth > 0.0 ? x - (worldWidth * Math.Floor((x + (worldWidth / 2.0)) / worldWidth)) : x;
        return new WorldPoint(x, site.Center.Z + (Math.Sin(angle) * reach));
    }

    /// <summary>Gives how far a square of half side 1 reaches along an axis.</summary>
    /// <param name="yaw">The square's turn.</param>
    /// <param name="axis">The axis's turn.</param>
    private static double Spread(double yaw, double axis) => Math.Abs(Math.Cos(yaw - axis)) + Math.Abs(Math.Sin(yaw - axis));

    /// <summary>Gives the short way between two places of a world that wraps.</summary>
    /// <param name="difference">The difference of their X values.</param>
    /// <param name="worldWidth">The world's width, or 0 for one that does not wrap.</param>
    internal static double Short(double difference, double worldWidth) => worldWidth > 0.0 ? difference - (worldWidth * Math.Round(difference / worldWidth)) : difference;
}
