using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>Decides where the camera looks when a match opens and when an observer follows the units.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>unitFrameBox.ts</c>, with three hexes of padding on every side, and takes the opening position from <c>doc/ux/map-surface.md</c>.</para>
/// <para>When to use: When a match opens, and once per turn while observing with the next-turn checkbox ticked.</para>
/// <para>Expected outcome: Boxes and hexes to frame. The Godot camera turns them into a pose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapFraming
{
    /// <summary>The padding around the units that an observer's camera frames, in hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the ground around the outermost units. The reference pads its box by three hexes shared between the two sides of one axis. The owner asked for three whole hexes beyond the units on every side.</para>
    /// <para>When to use: By the unit frame of an observer and of Follow units.</para>
    /// <para>Expected outcome: 3, added to each side of the box of the units' hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PadHexes = 3;

    /// <summary>The padding around a hex or a few hexes that the camera goes to, in hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's opening glide and a documentation picture show their hexes with one hex of ground around them.</para>
    /// <para>When to use: By those fits.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int CellPadHexes = 1;

    /// <summary>Pads a box of hexes on every side and keeps it inside the map.</summary>
    /// <remarks>
    /// <para>Purpose: Frames the visible units with the given number of hexes of ground around them, as far as the map reaches.</para>
    /// <para>When to use: When the camera frames the units of a turn or a beat.</para>
    /// <para>Expected outcome: The padded box clamped to the limit, or null when an input is not finite or the box lies outside the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The box that holds the units' hexes.</param>
    /// <param name="steps">The size of one hex.</param>
    /// <param name="padHexes">The hexes to add on each side.</param>
    /// <param name="limit">The box that the camera may not leave.</param>
    public static LatLngBox? UnitFrameBox(LatLngBox unit, HexSteps steps, int padHexes, LatLngBox limit)
    {
        if (!IsFinite(unit) || !IsFinite(limit) || unit.South > unit.North || unit.West > unit.East || limit.South > limit.North || limit.West > limit.East)
        {
            return null;
        }

        double pad = Math.Max(0, padHexes);
        double latPad = steps.Latitude > 0 && double.IsFinite(steps.Latitude) ? pad * steps.Latitude : 0;
        double lngPad = steps.Longitude > 0 && double.IsFinite(steps.Longitude) ? pad * steps.Longitude : 0;
        var clamped = new LatLngBox(Math.Max(limit.South, unit.South - latPad), Math.Max(limit.West, unit.West - lngPad), Math.Min(limit.North, unit.North + latPad), Math.Min(limit.East, unit.East + lngPad));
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
}
