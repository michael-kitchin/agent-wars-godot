namespace AgentWars.Presentation.Surface;

/// <summary>Finds the camera pose that shows an outline on the ground inside one area of the window.</summary>
/// <remarks>
/// <para>Purpose: The reference fits a box with a flat map, where the box's width and height on the screen follow from the zoom alone. The camera here looks down at a tilt and with perspective, so the ground near the bottom of the window is shown larger than the ground near the top, and a fit that treats the view as flat leaves the near corners of the box off the screen. This projects the outline through the real camera and moves the target and the distance until every point of it lies inside the area.</para>
/// <para>When to use: When the map frames units, at the camera's own turn and the window's size.</para>
/// <para>Expected outcome: A pose with the given turn, whose distance lies inside the limits, that keeps the core points out from under the panels that cover the area. When the outline needs more than the widest distance, the pose is at the widest distance with its target where the fewest of the core points are cut off or hidden.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OutlineFit
{
    /// <summary>How many rounds of moving and scaling the fit takes at most.</summary>
    /// <remarks>
    /// <para>Purpose: Each round projects the outline and corrects the target and the distance. The corrections shrink fast, so a few rounds settle it.</para>
    /// <para>When to use: By <see cref="PoseFor"/>.</para>
    /// <para>Expected outcome: 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int Rounds = 40;

    /// <summary>The share by which the last check steps the distance out while a point is still outside.</summary>
    /// <remarks>
    /// <para>Purpose: The rounds settle close to the exact fit, and may leave a point a fraction of a pixel outside. The last check steps out until none is.</para>
    /// <para>When to use: By <see cref="PoseFor"/>.</para>
    /// <para>Expected outcome: 1.01.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double StepOut = 1.01;

    /// <summary>The score of one point cut off, against the distances on the ground that break ties.</summary>
    /// <remarks>
    /// <para>Purpose: Much larger than any distance on a map, so a target that shows one more point always wins.</para>
    /// <para>When to use: By the score of a cut.</para>
    /// <para>Expected outcome: One million.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double OutsideWeight = 1_000_000.0;

    /// <summary>Gives the pose that shows every point of an outline inside an area of the window.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from the outline's middle at the distance of a flat fit. Each round projects the points, moves the target by the ground between the middle of the points on the screen and the middle of the area, and scales the distance by the larger share of the area that the points fill. A last check steps the distance out until every point is inside, within the limits.</para>
    /// <para>When to use: By the camera rig's fit.</para>
    /// <para>Expected outcome: The pose, or null when the outline is empty, a number is not finite, or the window or the area has no size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points on the ground, in world units, unwrapped around their middle.</param>
    /// <param name="core">The points that matter most when the whole outline cannot be shown, such as the units' own hexes, unwrapped the same way.</param>
    /// <param name="turn">The camera's rotation in degrees, which the fit keeps.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="area">The part of the window that the outline must fill.</param>
    /// <param name="limits">The camera's limits.</param>
    public static CameraPose? PoseFor(IReadOnlyList<WorldPoint> outline, IReadOnlyList<WorldPoint> core, double turn, (double Width, double Height) window, VisibleMapArea area, CameraLimits limits)
    {
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(core);
        ArgumentNullException.ThrowIfNull(limits);
        if (outline.Count == 0 || !(window.Width > 0 && window.Height > 0 && area.Width > 0 && area.Height > 0) || outline.Any(point => !double.IsFinite(point.X) || !double.IsFinite(point.Z)))
        {
            return null;
        }

        double west = outline.Min(point => point.X);
        double east = outline.Max(point => point.X);
        double north = outline.Min(point => point.Z);
        double south = outline.Max(point => point.Z);
        var pose = new CameraPose((west + east) / 2.0, (north + south) / 2.0, Clamp(CameraFit.Distance(east - west, south - north, 0.0, limits), limits, turn), turn);
        for (int round = 0; round < Rounds; round++)
        {
            if (Bounds(outline, pose, window) is not { } bounds)
            {
                pose = pose with { Distance = Clamp(pose.Distance * 2.0, limits, turn) };
                continue;
            }

            (double fromX, double fromZ) = GroundAt(pose, window, (bounds.Left + bounds.Right) / 2.0, (bounds.Top + bounds.Bottom) / 2.0);
            (double toX, double toZ) = GroundAt(pose, window, area.Left + (area.Width / 2.0), area.Top + (area.Height / 2.0));
            double share = Math.Max((bounds.Right - bounds.Left) / area.Width, (bounds.Bottom - bounds.Top) / area.Height);
            double distance = Clamp(pose.Distance * Math.Max(share, 1e-3), limits, turn);
            var next = new CameraPose(pose.TargetX + (fromX - toX), pose.TargetZ + (fromZ - toZ), distance, turn);
            bool settled = Math.Abs(share - 1.0) < 1e-5 || distance == pose.Distance;
            bool still = Math.Abs(next.TargetX - pose.TargetX) + Math.Abs(next.TargetZ - pose.TargetZ) < pose.Distance * 1e-6;
            pose = next;
            if (settled && still)
            {
                break;
            }
        }

        while (pose.Distance < limits.MaxDistanceAt(turn) && !Shown(outline, core, pose, window, area))
        {
            pose = pose with { Distance = Clamp(pose.Distance * StepOut, limits, turn) };
        }

        return Shown(outline, core, pose, window, area) ? pose : LeastCut(core.Count > 0 ? core : outline, pose, window, area, limits);
    }

    /// <summary>Tells whether a pose shows the outline inside the area and leaves the core points out from under the panels.</summary>
    /// <remarks>
    /// <para>Purpose: The outline is padded around the units, so its corners may lie under the minimap, but the units' own hexes may not.</para>
    /// <para>When to use: By <see cref="PoseFor"/>.</para>
    /// <para>Expected outcome: True when the fit holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points on the ground.</param>
    /// <param name="core">The units' own hexes.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="area">The area, with its covered parts.</param>
    private static bool Shown(IReadOnlyList<WorldPoint> outline, IReadOnlyList<WorldPoint> core, CameraPose pose, (double Width, double Height) window, VisibleMapArea area) =>
        Inside(outline, pose, window, area) && !CoveredParts.AnyHidden(core, pose, window, area.Covered);

    /// <summary>Moves the target of a pose at the widest distance to where the least of the outline is cut off.</summary>
    /// <remarks>
    /// <para>Purpose: When the outline is larger than the widest view, as units spread around the world are, centering it on the screen wastes the top of the window, where the tilted view shows the widest ground, and cuts off both sides. This tries targets on a grid around the centered one, along the view and across it, and keeps the one that leaves the least of the core points, such as the units' own hexes, outside the ground that the area shows. Among the targets that cut nothing, it keeps the one that shares the slack evenly between opposite edges, so the slack is shared on every side and no unit stands on the edge while the other side shows empty ground. A fine grid around the best coarse target settles it. The cut is measured on the ground, because the perspective squeezes far ground into few pixels.</para>
    /// <para>When to use: By <see cref="PoseFor"/>, when the widest distance cannot show the whole outline.</para>
    /// <para>Expected outcome: The pose with the best target, whose Z stays on the map. The centered pose when no target does better.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points to keep in view.</param>
    /// <param name="centered">The pose at the widest distance, centered on the outline.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="area">The area.</param>
    /// <param name="limits">The camera's limits, which hold the map's depth.</param>
    private static CameraPose LeastCut(IReadOnlyList<WorldPoint> outline, CameraPose centered, (double Width, double Height) window, VisibleMapArea area, CameraLimits limits)
    {
        const int steps = 20;
        double reach = centered.Distance * 0.6;
        double halfDepth = limits.WorldDepth / 2.0;
        CameraPose best = centered;
        double bestCut = Cut(outline, centered, window, area);

        // A coarse grid around the centered target, then a fine one around the best of it.
        foreach (bool fine in new[] { false, true })
        {
            CameraPose around = best;
            double span = fine ? reach / steps : reach;
            for (int along = -steps; along <= steps; along++)
            {
                for (int across = -steps; across <= steps; across++)
                {
                    (double x, double z) = CameraPose.Rotate(span * across / steps, span * along / steps, centered.RotationDegrees);
                    CameraPose tried = around with { TargetX = around.TargetX + x, TargetZ = Math.Clamp(around.TargetZ + z, -halfDepth, halfDepth) };
                    double cut = Cut(outline, tried, window, area);
                    if (cut < bestCut - 1e-9)
                    {
                        best = tried;
                        bestCut = cut;
                    }
                }
            }
        }

        return best;
    }

    /// <summary>Measures how far the points of an outline lie outside the ground that an area shows.</summary>
    /// <remarks>
    /// <para>Purpose: The score that <see cref="LeastCut"/> keeps lowest.</para>
    /// <para>When to use: By <see cref="LeastCut"/>.</para>
    /// <para>Expected outcome: The number of points outside the area's footprint times <see cref="OutsideWeight"/>, plus the sum of their distances on the ground from it. When none is outside, the negative of the sum of two margins, the smaller of the points' distances inside the top and the bottom edges and the smaller of those inside the left and the right edges, so a lower score centers the points both ways.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="area">The area.</param>
    private static double Cut(IReadOnlyList<WorldPoint> outline, CameraPose pose, (double Width, double Height) window, VisibleMapArea area)
    {
        double right = area.Left + area.Width;
        double bottom = area.Top + area.Height;
        (double X, double Z)[] footprint =
        [
            GroundAt(pose, window, area.Left, area.Top),
            GroundAt(pose, window, right, area.Top),
            GroundAt(pose, window, right, bottom),
            GroundAt(pose, window, area.Left, bottom),
        ];
        int outside = 0;
        double distance = 0.0;
        double[] margins = [double.MaxValue, double.MaxValue, double.MaxValue, double.MaxValue];
        CameraProjector? projector = area.Covered.IsDefaultOrEmpty ? null : new CameraProjector(pose, window.Width, window.Height);
        foreach (WorldPoint point in outline)
        {
            double gap = DistanceOutside(footprint, point.X, point.Z);
            if (!(gap > 0.0) && projector?.Project(point.X, 0.0, point.Z) is { } at)
            {
                // A point under a panel counts as cut off, by the ground it must move to come out.
                gap = CoveredParts.Escape(area.Covered, at.X, at.Y) / Math.Max(at.Scale, 1e-9);
            }

            outside += gap > 0.0 ? 1 : 0;
            distance += Math.Max(gap, 0.0);
            for (int edge = 0; edge < 4; edge++)
            {
                margins[edge] = Math.Min(margins[edge], InsideOf(footprint, edge, point.X, point.Z));
            }
        }

        // Fewer points cut off always wins, and the distance breaks ties. With nothing cut off, the larger of the smaller margins across and along the view wins, which centers the points both ways.
        return outside > 0 ? (outside * OutsideWeight) + distance : -(Math.Min(margins[0], margins[2]) + Math.Min(margins[1], margins[3]));
    }

    /// <summary>Gives how far a point lies inside one edge of a convex quadrilateral.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="Cut"/>, which balances the margins on opposite edges.</para>
    /// <para>When to use: By <see cref="Cut"/>.</para>
    /// <para>Expected outcome: The distance from the edge's line, positive on the side of the shape's middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corners">The corners, in order around the shape.</param>
    /// <param name="edge">The edge, from corner <paramref name="edge"/> to the next.</param>
    /// <param name="x">The point's X.</param>
    /// <param name="z">The point's Z.</param>
    private static double InsideOf((double X, double Z)[] corners, int edge, double x, double z)
    {
        (double ax, double az) = corners[edge];
        (double bx, double bz) = corners[(edge + 1) % corners.Length];
        double ex = bx - ax;
        double ez = bz - az;
        double length = Math.Sqrt((ex * ex) + (ez * ez));
        if (!(length > 0.0))
        {
            return 0.0;
        }

        double middleX = corners.Average(corner => corner.X);
        double middleZ = corners.Average(corner => corner.Z);
        double side = Math.Sign((ex * (middleZ - az)) - (ez * (middleX - ax)));
        return side * ((ex * (z - az)) - (ez * (x - ax))) / length;
    }

    /// <summary>Gives the signed distance from a point to the edge of a convex quadrilateral.</summary>
    /// <remarks>
    /// <para>Purpose: Part of <see cref="Cut"/>.</para>
    /// <para>When to use: By <see cref="Cut"/>.</para>
    /// <para>Expected outcome: The distance to the nearest edge, positive outside and negative inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="corners">The corners, in order around the shape.</param>
    /// <param name="x">The point's X.</param>
    /// <param name="z">The point's Z.</param>
    private static double DistanceOutside((double X, double Z)[] corners, double x, double z)
    {
        bool anyLeft = false;
        bool anyRight = false;
        double nearest = double.MaxValue;
        for (int index = 0; index < corners.Length; index++)
        {
            (double ax, double az) = corners[index];
            (double bx, double bz) = corners[(index + 1) % corners.Length];
            double ex = bx - ax;
            double ez = bz - az;
            double side = (ex * (z - az)) - (ez * (x - ax));
            anyLeft |= side > 0;
            anyRight |= side < 0;
            double length = (ex * ex) + (ez * ez);
            double share = length > 0 ? Math.Clamp((((x - ax) * ex) + ((z - az) * ez)) / length, 0.0, 1.0) : 0.0;
            double dx = x - (ax + (share * ex));
            double dz = z - (az + (share * ez));
            nearest = Math.Min(nearest, Math.Sqrt((dx * dx) + (dz * dz)));
        }

        return anyLeft && anyRight ? nearest : -nearest;
    }

    /// <summary>Tells whether every point of an outline is shown inside an area.</summary>
    /// <remarks>
    /// <para>Purpose: The test that a fit holds, within half a pixel.</para>
    /// <para>When to use: By <see cref="PoseFor"/>, and by tests.</para>
    /// <para>Expected outcome: True when every point lies in front of the camera and inside the area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points on the ground.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="area">The area.</param>
    public static bool Inside(IReadOnlyList<WorldPoint> outline, CameraPose pose, (double Width, double Height) window, VisibleMapArea area)
    {
        ArgumentNullException.ThrowIfNull(outline);
        const double slack = 0.5;
        return Bounds(outline, pose, window) is { } bounds
            && bounds.Left >= area.Left - slack
            && bounds.Top >= area.Top - slack
            && bounds.Right <= area.Left + area.Width + slack
            && bounds.Bottom <= area.Top + area.Height + slack;
    }

    /// <summary>Gives the box on the screen around the projected points.</summary>
    /// <remarks>
    /// <para>Purpose: The size and the middle of the outline as the camera shows it.</para>
    /// <para>When to use: By the fit.</para>
    /// <para>Expected outcome: The box in pixels, or null when a point lies behind the camera.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outline">The points.</param>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    private static (double Left, double Top, double Right, double Bottom)? Bounds(IReadOnlyList<WorldPoint> outline, CameraPose pose, (double Width, double Height) window)
    {
        var projector = new CameraProjector(pose, window.Width, window.Height);
        double left = double.MaxValue;
        double top = double.MaxValue;
        double right = double.MinValue;
        double bottom = double.MinValue;
        foreach (WorldPoint point in outline)
        {
            if (projector.Project(point.X, 0.0, point.Z) is not { } shown)
            {
                return null;
            }

            left = Math.Min(left, shown.X);
            right = Math.Max(right, shown.X);
            top = Math.Min(top, shown.Y);
            bottom = Math.Max(bottom, shown.Y);
        }

        return (left, top, right, bottom);
    }

    /// <summary>Gives the ground point under a pixel.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the target by ground, so the middle of the points comes to the middle of the area.</para>
    /// <para>When to use: By the fit.</para>
    /// <para>Expected outcome: The world X and Z under the pixel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pose">The pose.</param>
    /// <param name="window">The window's width and height in pixels.</param>
    /// <param name="x">The pixel's X.</param>
    /// <param name="y">The pixel's Y.</param>
    private static (double X, double Z) GroundAt(CameraPose pose, (double Width, double Height) window, double x, double y)
    {
        double sideX = (x - (window.Width / 2.0)) / (window.Width / 2.0);
        double sideY = ((window.Height / 2.0) - y) / (window.Height / 2.0);
        return CameraFootprint.GroundAt(pose, window.Width / window.Height, sideX, sideY);
    }

    /// <summary>Keeps a distance inside the limits.</summary>
    /// <remarks>
    /// <para>Purpose: The same range as <see cref="CameraPose.WithDistance"/>.</para>
    /// <para>When to use: By the fit.</para>
    /// <para>Expected outcome: The distance between the nearest and the widest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The distance.</param>
    /// <param name="limits">The limits.</param>
    /// <param name="turn">The camera's rotation in degrees, on which the widest distance depends.</param>
    private static double Clamp(double distance, CameraLimits limits, double turn) => Math.Min(Math.Max(distance, CameraPose.MinDistance), limits.MaxDistanceAt(turn));
}
