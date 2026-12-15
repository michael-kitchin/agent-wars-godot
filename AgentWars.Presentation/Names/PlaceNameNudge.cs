namespace AgentWars.Presentation.Names;

/// <summary>Moves the broad names off the narrower ones that lie on them.</summary>
/// <remarks>
/// <para>Purpose: Port of the reference's <c>mapLabelNudge.ts</c>. The last kind that is present (the foreground) never moves. A name of an earlier kind takes the nearest clear spot within 60 pixels, in steps of 12, and keeps its last shift while that still works.</para>
/// <para>When to use: After <see cref="PlaceNamePlacement.Place"/>, for the land names.</para>
/// <para>Expected outcome: The names in the same order, some of them moved.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlaceNameNudge
{
    /// <summary>The farthest a land name moves, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_NUDGE_MAX_PX</c>.</para>
    /// <para>When to use: To build the offsets.</para>
    /// <para>Expected outcome: 60.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MaxShiftPx = 60.0;

    /// <summary>The size of one step of a shift, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_NUDGE_STEP_PX</c>.</para>
    /// <para>When to use: To build the offsets.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double StepPx = 12.0;

    /// <summary>The space kept to the foreground names when counting overlaps, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_NUDGE_GAP_PX</c>.</para>
    /// <para>When to use: By the overlap count.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const double GapPx = 2.0;

    /// <summary>The offsets of a land name, nearest first.</summary>
    /// <remarks>
    /// <para>Purpose: <c>LABEL_NUDGE_OFFSETS</c>, made once.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: The 60-pixel offsets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlyList<PlaceNameShift> LandOffsets = OffsetsWithin(MaxShiftPx);

    /// <summary>Lists the shifts to try, nearest first.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>labelNudgeOffsetsWithin</c>. All multiples of 12 in a square whose length is within the maximum, ordered by length, then by the smaller absolute dx, then by dy, then by dx.</para>
    /// <para>When to use: By the nudge (60 pixels), the water placement (36) and the last step of the frame.</para>
    /// <para>Expected outcome: The offsets, the zero shift first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maxPx">The farthest shift in pixels.</param>
    public static IReadOnlyList<PlaceNameShift> OffsetsWithin(double maxPx)
    {
        int steps = (int)(maxPx / StepPx);
        IEnumerable<double> values = Enumerable.Range(0, (steps * 2) + 1).Select(index => (index - steps) * StepPx);
        return
        [
            .. values.SelectMany(dx => values.Select(dy => new PlaceNameShift(dx, dy)))
                .Where(offset => offset.Length <= maxPx)
                .OrderBy(offset => offset, Comparer<PlaceNameShift>.Create(CompareOffsets)),
        ];
    }

    /// <summary>Moves the names that lie under the foreground names.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>nudgeBroadLabels</c>. With one kind only, nothing moves. Each name of an earlier kind is moved in turn, and the ones moved before it count as obstacles.</para>
    /// <para>When to use: For the land names of a frame.</para>
    /// <para>Expected outcome: The same names, with <see cref="PlacedPlaceName.Shift"/> set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The placed names, in placement order.</param>
    /// <param name="view">The view.</param>
    /// <param name="previous">The shifts of the last frame by feature id.</param>
    public static IReadOnlyList<PlacedPlaceName> NudgeBroad(IReadOnlyList<PlacedPlaceName> labels, PlaceNameView view, IReadOnlyDictionary<string, PlaceNameShift> previous)
    {
        if (labels.Count == 0)
        {
            return [];
        }

        PlaceNameKind foregroundKind = labels[^1].Kind;
        PlacedPlaceName[] foreground = [.. labels.Where(label => label.Kind == foregroundKind)];
        PlacedPlaceName[] current = [.. labels.Select(label => label.ShiftedBy(PlaceNameShift.None))];
        if (foreground.Length == labels.Count)
        {
            return current;
        }

        for (int index = 0; index < current.Length; index++)
        {
            PlacedPlaceName label = current[index];
            if (label.Kind != foregroundKind)
            {
                current[index] = label.ShiftedBy(Choose(new Obstacles(current, foreground, foregroundKind, view), label, previous));
            }
        }

        return current;
    }

    /// <summary>Compares two offsets for the order of trying.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>compareNudgeOffsets</c>.</para>
    /// <para>When to use: By <see cref="OffsetsWithin"/>.</para>
    /// <para>Expected outcome: Negative when the left is tried first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first offset.</param>
    /// <param name="right">The second offset.</param>
    private static int CompareOffsets(PlaceNameShift left, PlaceNameShift right)
    {
        int length = left.Length.CompareTo(right.Length);
        if (length != 0)
        {
            return length;
        }

        int absoluteDx = Math.Abs(left.Dx).CompareTo(Math.Abs(right.Dx));
        if (absoluteDx != 0)
        {
            return absoluteDx;
        }

        return left.Dy != right.Dy ? left.Dy.CompareTo(right.Dy) : left.Dx.CompareTo(right.Dx);
    }

    /// <summary>Chooses the shift of one name.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>chooseNudge</c>. No shift if clear, else last frame's shift if clear, else the first clear offset, else the allowed offset with the fewest overlaps, else none.</para>
    /// <para>When to use: By <see cref="NudgeBroad"/>.</para>
    /// <para>Expected outcome: The shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="obstacles">What the name must avoid.</param>
    /// <param name="label">The name.</param>
    /// <param name="previous">The shifts of the last frame.</param>
    private static PlaceNameShift Choose(Obstacles obstacles, PlacedPlaceName label, IReadOnlyDictionary<string, PlaceNameShift> previous)
    {
        if (obstacles.IsClear(label, PlaceNameShift.None))
        {
            return PlaceNameShift.None;
        }

        if (previous.TryGetValue(label.FeatureId, out PlaceNameShift last) && obstacles.IsClear(label, last))
        {
            return last;
        }

        PlaceNameShift? best = null;
        int bestCount = int.MaxValue;
        foreach (PlaceNameShift offset in LandOffsets)
        {
            if (!obstacles.IsAllowed(label, offset))
            {
                continue;
            }

            int count = obstacles.OverlapCount(label, offset);
            if (count == 0)
            {
                return offset;
            }

            if (count < bestCount)
            {
                best = offset;
                bestCount = count;
            }
        }

        return best ?? PlaceNameShift.None;
    }

    /// <summary>What a shifted name has to avoid.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>NudgeChoice</c>, with its three tests.</para>
    /// <para>When to use: By <see cref="Choose"/>.</para>
    /// <para>Expected outcome: Answers about one name at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Current">The names as they stand, moved ones included.</param>
    /// <param name="Foreground">The names that never move.</param>
    /// <param name="ForegroundKind">The foreground kind.</param>
    /// <param name="View">The view.</param>
    private sealed record Obstacles(PlacedPlaceName[] Current, PlacedPlaceName[] Foreground, PlaceNameKind ForegroundKind, PlaceNameView View)
    {
        /// <summary>Tells whether a shift is allowed and touches no foreground name.</summary>
        /// <remarks>
        /// <para>Purpose: Port of <c>isClear</c>.</para>
        /// <para>When to use: For the first tries.</para>
        /// <para>Expected outcome: True when clear.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="label">The name.</param>
        /// <param name="shift">The shift to test.</param>
        public bool IsClear(PlacedPlaceName label, PlaceNameShift shift) => IsAllowed(label, shift) && OverlapCount(label, shift) == 0;

        /// <summary>Tells whether a shift keeps the name inside the view and off the other moving names.</summary>
        /// <remarks>
        /// <para>Purpose: Port of <c>isAllowed</c>. The other broad names count with their present places.</para>
        /// <para>When to use: For every offset that is tried.</para>
        /// <para>Expected outcome: True when allowed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="label">The name.</param>
        /// <param name="shift">The shift to test.</param>
        public bool IsAllowed(PlacedPlaceName label, PlaceNameShift shift)
        {
            PlaceNameBox box = Shifted(label, shift);
            return box.IsInsideInset(View)
                && !Current.Any(other => !string.Equals(other.FeatureId, label.FeatureId, StringComparison.Ordinal) && other.Kind != ForegroundKind && box.Meets(other.Box, PlaceNameRules.CollisionPaddingPx));
        }

        /// <summary>Counts the foreground names that a shifted name touches.</summary>
        /// <remarks>
        /// <para>Purpose: Port of <c>overlapCount</c>, with 2 pixels kept.</para>
        /// <para>When to use: To rank the offsets when none is clear.</para>
        /// <para>Expected outcome: A count from 0.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="label">The name.</param>
        /// <param name="shift">The shift to test.</param>
        public int OverlapCount(PlacedPlaceName label, PlaceNameShift shift)
        {
            PlaceNameBox box = Shifted(label, shift);
            return Foreground.Count(other => box.Meets(other.Box, GapPx));
        }

        /// <summary>Gives the box of a name moved by a shift.</summary>
        /// <remarks>
        /// <para>Purpose: Port of <c>shiftedBox</c>. The name's present place plus the shift.</para>
        /// <para>When to use: By the tests above.</para>
        /// <para>Expected outcome: The box.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="label">The name.</param>
        /// <param name="shift">The shift.</param>
        private static PlaceNameBox Shifted(PlacedPlaceName label, PlaceNameShift shift) => new(label.X + shift.Dx, label.Y + shift.Dy, label.Width, label.Height);
    }
}
