using System.Collections.Immutable;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Panels;

/// <summary>The wall of the legend's Fortified chip.</summary>
/// <remarks>
/// <para>Purpose: A level 4 wall seen from above, from the same outlines as the map's walls (<see cref="FortificationWalls.TopView"/>), fitted into the chip.</para>
/// <para>When to use: When the chip is drawn.</para>
/// <para>Expected outcome: Four-cornered pieces inside the chip.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LegendWall
{
    /// <summary>The radius of the hex that the chip's wall is taken from, in world units.</summary>
    /// <remarks>
    /// <para>Purpose: A wall's widths are fixed, so a smaller hex gives thicker walls against its size. This is far smaller than a map's hex, so that the wall reads in a chip a few pixels high.</para>
    /// <para>When to use: By <see cref="Pieces"/>.</para>
    /// <para>Expected outcome: 1.6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double HexRadius = 1.6;

    /// <summary>How far down the stone side shows under each top of the chip's wall, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: Seen straight from above a wall has only its tops, so a sliver of gray below them shows the stone sides of the map's walls.</para>
    /// <para>When to use: By the legend chip, which draws the pieces this far down in <see cref="WallDimensions.SideColor"/> and then in place in the wall's color.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SideDrop = 1.0;

    /// <summary>Gives the pieces of the wall, filling a box.</summary>
    /// <param name="width">The box's width.</param>
    /// <param name="height">The box's height.</param>
    /// <returns>Each piece as its four corners, scaled alike in both directions to the largest size that fits, and centered.</returns>
    public static ImmutableArray<ImmutableArray<PlanePoint>> Pieces(double width, double height)
    {
        ImmutableArray<ImmutableArray<PlanePoint>> wall = FortificationWalls.TopView(HexRadius);
        PlanePoint[] points = [.. wall.SelectMany(piece => piece)];
        double scale = Math.Min(width / (2.0 * points.Max(point => Math.Abs(point.X))), height / (2.0 * points.Max(point => Math.Abs(point.Y))));
        return [.. wall.Select(piece => piece.Select(point => new PlanePoint((width / 2.0) + (point.X * scale), (height / 2.0) + (point.Y * scale))).ToImmutableArray())];
    }
}
