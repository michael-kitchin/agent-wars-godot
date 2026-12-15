namespace AgentWars.Presentation.Names;

/// <summary>Settles the water names around the land names.</summary>
/// <remarks>
/// <para>Purpose: Port of the reference's <c>mapWaterLabelPlacement.ts</c>. Water names go in order. Each tries no shift, last frame's shift, then the offsets within 36 pixels, and takes the first spot inside the view that clears the land names and the water names already settled. A name with no such spot is left out, and at most 40 are kept.</para>
/// <para>When to use: After the land names are nudged.</para>
/// <para>Expected outcome: The settled water names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WaterNamePlacement
{
    /// <summary>The farthest a water name moves, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>WATER_LABEL_NUDGE_MAX_PX</c>.</para>
    /// <para>When to use: To build the offsets.</para>
    /// <para>Expected outcome: 36.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxShiftPx = 36.0;

    /// <summary>The most water names in one frame.</summary>
    /// <remarks>
    /// <para>Purpose: <c>MAX_WATER_LABELS_PER_FRAME</c>.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: 40.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxNames = 40;

    /// <summary>The offsets of a water name, nearest first.</summary>
    /// <remarks>
    /// <para>Purpose: <c>WATER_NUDGE_OFFSETS</c>, made once.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: The 36-pixel offsets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlyList<PlaceNameShift> Offsets = PlaceNameNudge.OffsetsWithin(MaxShiftPx);

    /// <summary>Settles the water names of a frame.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>settleWaterLabels</c>.</para>
    /// <para>When to use: Once a frame, with the water names that <see cref="PlaceNamePlacement.ChooseAnchors"/> chose.</para>
    /// <para>Expected outcome: At most 40 names, each at a clear spot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="water">The chosen water names, in order.</param>
    /// <param name="view">The view.</param>
    /// <param name="landBoxes">The boxes of the land names, moved ones included.</param>
    /// <param name="previous">The water shifts of the last frame by feature id.</param>
    public static IReadOnlyList<PlacedPlaceName> Settle(IReadOnlyList<PlacedPlaceName> water, PlaceNameView view, IReadOnlyList<PlaceNameBox> landBoxes, IReadOnlyDictionary<string, PlaceNameShift> previous)
    {
        var accepted = new List<PlacedPlaceName>();
        foreach (PlacedPlaceName label in water)
        {
            if (accepted.Count >= MaxNames)
            {
                break;
            }

            PlaceNameShift? shift = FirstClearShift(label, accepted, view, landBoxes, previous);
            if (shift is not null)
            {
                accepted.Add(label.ShiftedBy(shift.Value));
            }
        }

        return accepted;
    }

    /// <summary>Finds the first shift that leaves a name at a clear spot.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>firstClearNudge</c> and <c>isClearSpot</c>: the shifts are tried as none, last frame's, then the offsets.</para>
    /// <para>When to use: By <see cref="Settle"/>.</para>
    /// <para>Expected outcome: The shift, or null when every spot is blocked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The name.</param>
    /// <param name="accepted">The water names already settled.</param>
    /// <param name="view">The view.</param>
    /// <param name="landBoxes">The land names' boxes.</param>
    /// <param name="previous">The shifts of the last frame.</param>
    private static PlaceNameShift? FirstClearShift(PlacedPlaceName label, List<PlacedPlaceName> accepted, PlaceNameView view, IReadOnlyList<PlaceNameBox> landBoxes, IReadOnlyDictionary<string, PlaceNameShift> previous)
    {
        IEnumerable<PlaceNameShift> attempts = previous.TryGetValue(label.FeatureId, out PlaceNameShift last)
            ? Offsets.Prepend(last).Prepend(PlaceNameShift.None)
            : Offsets.Prepend(PlaceNameShift.None);
        foreach (PlaceNameShift shift in attempts)
        {
            var box = new PlaceNameBox(label.X + shift.Dx, label.Y + shift.Dy, label.Width, label.Height);
            if (box.IsInsideInset(view)
                && !landBoxes.Any(land => box.Meets(land, PlaceNameRules.CollisionPaddingPx))
                && !accepted.Any(other => box.Meets(other.Box, PlaceNameRules.CollisionPaddingPx)))
            {
                return shift;
            }
        }

        return null;
    }
}
