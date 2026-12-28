using System.Collections.Immutable;

namespace AgentWars.Presentation.Surface;

/// <summary>A part of the window that a panel covers, over the map.</summary>
/// <remarks>
/// <para>Purpose: The minimap and the message dock float over corners of the map. A unit drawn under one of them is not in view, although it lies inside <see cref="VisibleMapArea"/>.</para>
/// <para>When to use: Listed in <see cref="VisibleMapArea.Covered"/> when the map frames units.</para>
/// <para>Expected outcome: An immutable rectangle in window pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Left">The left edge in pixels.</param>
/// <param name="Top">The top edge in pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
public readonly record struct CoveredPart(double Left, double Top, double Width, double Height);

/// <summary>Finds the points that the covered parts of the window hide.</summary>
/// <remarks>
/// <para>Purpose: The fit of units keeps each unit's hex out from under the panels, and scores the targets that cannot by how far their hidden hexes are from coming out.</para>
/// <para>When to use: By <see cref="OutlineFit"/>.</para>
/// <para>Expected outcome: Counts and distances in pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CoveredParts
{
    /// <summary>How far around a panel a hex's middle must stay, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: A unit's piece is drawn around the middle of its hex and hovers over it, so a middle just outside the panel still leaves half the piece under it.</para>
    /// <para>When to use: By the test of a hidden point.</para>
    /// <para>Expected outcome: 24.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double PieceMargin = 24.0;

    /// <summary>Gives how far a point on the screen must move to come out from under the panels.</summary>
    /// <remarks>
    /// <para>Purpose: Zero for a point that no panel hides. A point under a panel, or within <see cref="PieceMargin"/> of one, must move out by the shortest way across the nearest edge.</para>
    /// <para>When to use: For each projected point of a fit.</para>
    /// <para>Expected outcome: A distance in pixels, zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="covered">The covered parts, which may be default.</param>
    /// <param name="x">The point's X in pixels.</param>
    /// <param name="y">The point's Y in pixels.</param>
    public static double Escape(ImmutableArray<CoveredPart> covered, double x, double y)
    {
        double escape = 0.0;
        if (covered.IsDefaultOrEmpty)
        {
            return escape;
        }

        foreach (CoveredPart part in covered)
        {
            double left = x - (part.Left - PieceMargin);
            double right = part.Left + part.Width + PieceMargin - x;
            double top = y - (part.Top - PieceMargin);
            double bottom = part.Top + part.Height + PieceMargin - y;
            if (left > 0.0 && right > 0.0 && top > 0.0 && bottom > 0.0)
            {
                escape = Math.Max(escape, Math.Min(Math.Min(left, right), Math.Min(top, bottom)));
            }
        }

        return escape;
    }

    /// <summary>Tells whether any point lies under a panel.</summary>
    /// <remarks>
    /// <para>Purpose: A fit that shows every point inside the area still fails when a panel hides one of them.</para>
    /// <para>When to use: By the fit, for the units' own hexes.</para>
    /// <para>Expected outcome: True when a point in front of the camera projects under a panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="points">The points on the ground.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="covered">The covered parts.</param>
    public static bool AnyHidden(IReadOnlyList<WorldPoint> points, CameraPose pose, (double Width, double Height) window, ImmutableArray<CoveredPart> covered)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (covered.IsDefaultOrEmpty)
        {
            return false;
        }

        var projector = new CameraProjector(pose, window.Width, window.Height);
        return points.Any(point => projector.Project(point.X, 0.0, point.Z) is { } at && Escape(covered, at.X, at.Y) > 0.0);
    }
}
