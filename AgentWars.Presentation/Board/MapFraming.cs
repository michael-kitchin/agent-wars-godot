using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>Decides where the camera looks when a match opens and when an observer follows the units.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>unitFrameBox.ts</c> and takes the opening position from <c>doc/ux/map-surface.md</c>.</para>
/// <para>When to use: When a match opens, and once per turn while observing with the next-turn checkbox ticked.</para>
/// <para>Expected outcome: Boxes and hexes to frame. The Godot camera turns them into a pose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapFraming
{
    /// <summary>The padding around the units that an observer's camera frames, in hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the outermost units off the edge of the screen.</para>
    /// <para>When to use: By <see cref="UnitFrameBox"/>.</para>
    /// <para>Expected outcome: 3, shared between the two sides of one axis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PadHexes = 3;

    /// <summary>Pads a box of units by three hexes on one axis and keeps it inside the map.</summary>
    /// <remarks>
    /// <para>Purpose: Frames the visible units. The axis that is padded is the one where the units are wide against the panel's shape.</para>
    /// <para>When to use: When the camera frames the units of a turn.</para>
    /// <para>Expected outcome: The padded box clamped to the limit, or null when an input is not finite or the panel has no size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The box that holds the units.</param>
    /// <param name="steps">The size of one hex.</param>
    /// <param name="panelWidth">The map panel's width in pixels.</param>
    /// <param name="panelHeight">The map panel's height in pixels.</param>
    /// <param name="limit">The box that the camera may not leave.</param>
    public static LatLngBox? UnitFrameBox(LatLngBox unit, HexSteps steps, double panelWidth, double panelHeight, LatLngBox limit)
    {
        if (!(panelWidth > 0 && panelHeight > 0 && double.IsFinite(panelWidth) && double.IsFinite(panelHeight)))
        {
            return null;
        }

        if (!IsFinite(unit) || !IsFinite(limit) || unit.South > unit.North || unit.West > unit.East || limit.South > limit.North || limit.West > limit.East)
        {
            return null;
        }

        double pad = PadHexes / 2.0;
        double latPad = steps.Latitude > 0 && double.IsFinite(steps.Latitude) ? pad * steps.Latitude : 0;
        double lngPad = steps.Longitude > 0 && double.IsFinite(steps.Longitude) ? pad * steps.Longitude : 0;
        bool widen = MercatorAspect(unit) >= panelWidth / panelHeight;
        LatLngBox padded = widen
            ? unit with { West = unit.West - lngPad, East = unit.East + lngPad }
            : unit with { South = unit.South - latPad, North = unit.North + latPad };
        var clamped = new LatLngBox(Math.Max(limit.South, padded.South), Math.Max(limit.West, padded.West), Math.Min(limit.North, padded.North), Math.Min(limit.East, padded.East));
        return clamped.South > clamped.North || clamped.West > clamped.East ? null : clamped;
    }

    /// <summary>Measures one hex as the gap to its neighbors.</summary>
    /// <remarks>
    /// <para>Purpose: Counterpart of <c>hexCenterSteps</c>, used to pad a frame by whole hexes.</para>
    /// <para>When to use: Once per framing, for any hex near the units.</para>
    /// <para>Expected outcome: The largest latitude and longitude gap between the hex's center and its neighbors', or null when both are 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex to measure.</param>
    public static HexSteps? StepsOf(HexCell cell)
    {
        LatLng center = HexGrid.Center(cell);
        double latStep = 0;
        double lngStep = 0;
        foreach (HexCell neighbor in HexGrid.Disk(cell, 1))
        {
            if (neighbor == cell)
            {
                continue;
            }

            LatLng point = HexGrid.Center(neighbor);
            latStep = Math.Max(latStep, Math.Abs(point.Latitude - center.Latitude));
            lngStep = Math.Max(lngStep, Math.Abs(WebMercator.AlignLongitude(point.Longitude, center.Longitude) - center.Longitude));
        }

        return latStep == 0 && lngStep == 0 ? null : new HexSteps(latStep, lngStep);
    }

    /// <summary>Gives the mean of the centers of some hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens a match on the mean of the centers of the player's ground units, with each longitude taken on the side of the first one, so that a group across the date line has a sensible middle.</para>
    /// <para>When to use: When the opening view is placed.</para>
    /// <para>Expected outcome: The mean point, or null when there is no hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes.</param>
    public static LatLng? MeanOf(IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        double? reference = null;
        double latitudes = 0.0;
        double longitudes = 0.0;
        int count = 0;
        foreach (HexCell cell in cells)
        {
            LatLng center = HexGrid.Center(cell);
            reference ??= center.Longitude;
            latitudes += center.Latitude;
            longitudes += WebMercator.AlignLongitude(center.Longitude, reference.Value);
            count++;
        }

        return count == 0 ? null : new LatLng(latitudes / count, longitudes / count);
    }

    /// <summary>Boxes the centers of some hexes, aligned to the first one's longitude.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the box of a set of units, even across 180 degrees.</para>
    /// <para>When to use: Before <see cref="UnitFrameBox"/>.</para>
    /// <para>Expected outcome: The smallest box around the centers, or null when there are no hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes.</param>
    public static LatLngBox? BoxOf(IEnumerable<HexCell> cells)
    {
        double? reference = null;
        double south = double.MaxValue;
        double north = double.MinValue;
        double west = double.MaxValue;
        double east = double.MinValue;
        foreach (HexCell cell in cells)
        {
            LatLng center = HexGrid.Center(cell);
            reference ??= center.Longitude;
            double longitude = WebMercator.AlignLongitude(center.Longitude, reference.Value);
            south = Math.Min(south, center.Latitude);
            north = Math.Max(north, center.Latitude);
            west = Math.Min(west, longitude);
            east = Math.Max(east, longitude);
        }

        return reference is null ? null : new LatLngBox(south, west, north, east);
    }

    /// <summary>Picks the hexes that a match opens toward.</summary>
    /// <remarks>
    /// <para>Purpose: A match opens one zoom level closer toward the viewer's infantry and armor, or any unit.</para>
    /// <para>When to use: When the first view of a match arrives.</para>
    /// <para>Expected outcome: The hexes of the viewer's infantry and armor, else those of any unit it has, else none, which means no closer. Empty for every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board of the first view.</param>
    public static ImmutableArray<HexCell> OpeningFocus(MapBoard board)
    {
        ArgumentNullException.ThrowIfNull(board);
        if (board.Viewer is not { } seat)
        {
            return [];
        }

        Owner owner = Owner.Of(seat);
        BoardUnit[] own = [.. board.Piles.SelectMany(pile => pile.Units).Where(unit => unit.Owner == owner)];
        BoardUnit[] ground = [.. own.Where(unit => unit.Type is UnitType.Infantry or UnitType.Armor)];
        return [.. (ground.Length > 0 ? ground : own).Select(unit => unit.Cell).Distinct().Order()];
    }

    /// <summary>Tells whether the camera should frame the units now.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>shouldApplyAutomaticUnitFrame</c>, so an observer is framed once per turn, in planning, when no playback runs.</para>
    /// <para>When to use: Each time a view arrives or a playback ends.</para>
    /// <para>Expected outcome: True only while observing with the checkbox ticked, in planning, with no playback, on a turn not yet framed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gate">The facts.</param>
    public static bool ShouldAutoFrame(AutoFrameGate gate)
    {
        ArgumentNullException.ThrowIfNull(gate);
        return gate.Observing && gate.AutoAdvance && gate.Phase == MatchPhase.Planning && !gate.PlaybackRunning && gate.FramedTurnNumber != gate.TurnNumber;
    }

    /// <summary>Tells whether every edge of a box is a finite number.</summary>
    /// <remarks>
    /// <para>Purpose: A box that is not finite cannot be framed.</para>
    /// <para>When to use: By <see cref="UnitFrameBox"/>.</para>
    /// <para>Expected outcome: True when all four numbers are finite.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The box.</param>
    private static bool IsFinite(LatLngBox box) => double.IsFinite(box.South) && double.IsFinite(box.West) && double.IsFinite(box.North) && double.IsFinite(box.East);

    /// <summary>Gives the width over the height of a box in Web Mercator.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which axis to pad.</para>
    /// <para>When to use: By <see cref="UnitFrameBox"/>.</para>
    /// <para>Expected outcome: The ratio, or infinity when the box has no height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The box.</param>
    private static double MercatorAspect(LatLngBox box)
    {
        double width = (box.East - box.West) * Math.PI / 180;
        double height = MercatorY(box.North) - MercatorY(box.South);
        return height == 0 ? double.PositiveInfinity : width / height;
    }

    /// <summary>Gives the Web Mercator y of a latitude.</summary>
    /// <remarks>
    /// <para>Purpose: Part of the aspect.</para>
    /// <para>When to use: By <see cref="MercatorAspect"/>.</para>
    /// <para>Expected outcome: The projected y.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="latitude">The latitude in degrees.</param>
    private static double MercatorY(double latitude) => Math.Log(Math.Tan((Math.PI / 4) + (latitude * Math.PI / 180 / 2)));
}
