namespace AgentWars.Presentation.Charts;

/// <summary>The rules for which turns a chart shows, and how zoom and pan change that.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's chartTurnWindow.ts, the zoom and pan functions of matchChartSeries.ts and chartZoom.ts. A chart opens on the newest 12 turns, or on the first 12 for a short match, and the player can zoom out to every turn.</para>
/// <para>When to use: By every chart and strip of the charts dialog.</para>
/// <para>Expected outcome: Pure functions with no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartTurnWindow
{
    /// <summary>How many turns a chart shows when it opens.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the first view readable.</para>
    /// <para>When to use: By <see cref="InitialTurnWindow"/>.</para>
    /// <para>Expected outcome: 12.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int InitialVisibleTurns = 12;

    /// <summary>The fewest turns that a zoom may leave, as the last turn shown minus the first.</summary>
    /// <remarks>
    /// <para>Purpose: Stops a zoom from shrinking to nothing.</para>
    /// <para>When to use: By the zoom of every chart.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double MinZoomSpanTurns = 2;

    /// <summary>The factor of one wheel step that zooms in.</summary>
    /// <remarks>
    /// <para>Purpose: A step out uses its inverse.</para>
    /// <para>When to use: By the wheel handler of every chart.</para>
    /// <para>Expected outcome: 0.8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double WheelZoomInFactor = 0.8;

    /// <summary>The window that a chart opens on.</summary>
    /// <remarks>
    /// <para>Purpose: A short series fills in from its first turn and keeps blank space on the right. After turn 12 the window slides with the newest turn.</para>
    /// <para>When to use: When a chart opens and while the player has not zoomed.</para>
    /// <para>Expected outcome: A range 11 turns wide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The recorded turns in order.</param>
    /// <returns>The window.</returns>
    public static TurnRange InitialTurnWindow(IReadOnlyList<int> turns)
    {
        ArgumentNullException.ThrowIfNull(turns);
        const int span = InitialVisibleTurns - 1;
        if (turns.Count == 0)
        {
            return new TurnRange(1, 1 + span);
        }

        int first = turns[0];
        int last = turns[^1];
        return last - first <= span ? new TurnRange(first, first + span) : new TurnRange(last - span, last);
    }

    /// <summary>The widest range that a zoom may show.</summary>
    /// <remarks>
    /// <para>Purpose: Every turn, widened to the opening window for a short series.</para>
    /// <para>When to use: As the limit of zoom and pan.</para>
    /// <para>Expected outcome: A range that holds every turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turns">The recorded turns in order.</param>
    /// <returns>The range.</returns>
    public static TurnRange ZoomExtentTurnRange(IReadOnlyList<int> turns)
    {
        TurnRange opening = InitialTurnWindow(turns);
        return turns.Count == 0 ? opening : new TurnRange(turns[0], Math.Max(turns[^1], opening.Max));
    }

    /// <summary>Compares two ranges by both ends.</summary>
    /// <remarks>
    /// <para>Purpose: Tells whether a view is the opening window.</para>
    /// <para>When to use: By the views.</para>
    /// <para>Expected outcome: True when both ends are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The first range.</param>
    /// <param name="right">The second range.</param>
    /// <returns>Whether they are the same.</returns>
    public static bool SameTurnRange(TurnRange left, TurnRange right) => left.Min == right.Min && left.Max == right.Max;

    /// <summary>Works out the view after the turns changed.</summary>
    /// <remarks>
    /// <para>Purpose: A chart that follows the newest turns keeps following them, a chart that was zoomed all the way out stays zoomed out, and a narrower zoom stays where the player left it.</para>
    /// <para>When to use: When new turns arrive while the dialog is open.</para>
    /// <para>Expected outcome: Null when the view is, or becomes, the opening window. Otherwise the kept view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The player's view, or null for the opening window.</param>
    /// <param name="previousTurns">The turns before the change.</param>
    /// <param name="nextTurns">The turns after it.</param>
    /// <param name="minSpan">The narrowest span a zoom may leave.</param>
    /// <returns>The view to keep.</returns>
    public static TurnRange? RefreshedTurnView(TurnRange? view, IReadOnlyList<int> previousTurns, IReadOnlyList<int> nextTurns, double minSpan)
    {
        if (view is not { } current)
        {
            return null;
        }

        TurnRange full = ZoomExtentTurnRange(nextTurns);
        TurnRange kept = SameTurnRange(current, ZoomExtentTurnRange(previousTurns)) ? full : ZoomedTurnRange(current, full, current.Min, 1, minSpan);
        return SameTurnRange(kept, InitialTurnWindow(nextTurns)) ? null : kept;
    }

    /// <summary>Zooms a range around an anchor.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the anchor at the same place on the axis, honors the narrowest span and stops at the full range.</para>
    /// <para>When to use: By the wheel handler.</para>
    /// <para>Expected outcome: The new range, inside the full range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The range now shown.</param>
    /// <param name="full">The widest range.</param>
    /// <param name="anchor">The turn under the pointer.</param>
    /// <param name="factor">Below 1 zooms in, above 1 zooms out.</param>
    /// <param name="minSpan">The narrowest span.</param>
    /// <returns>The new range.</returns>
    public static TurnRange ZoomedTurnRange(TurnRange range, TurnRange full, double anchor, double factor, double minSpan)
    {
        double fullSpan = full.Max - full.Min;
        double span = range.Max - range.Min;
        double nextSpan = Math.Max(minSpan, span * factor);
        if (nextSpan >= fullSpan)
        {
            return full;
        }

        double ratio = span > 0 ? (anchor - range.Min) / span : 0.5;
        return Clamped(anchor - ratio * nextSpan, nextSpan, full);
    }

    /// <summary>Pans a range by a number of turns.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the span and stops at the edge of the full range.</para>
    /// <para>When to use: By the drag handler.</para>
    /// <para>Expected outcome: The new range, inside the full range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The range now shown.</param>
    /// <param name="full">The widest range.</param>
    /// <param name="deltaTurns">How far to move, in turns.</param>
    /// <returns>The new range.</returns>
    public static TurnRange PannedTurnRange(TurnRange range, TurnRange full, double deltaTurns) =>
        Clamped(range.Min + deltaTurns, range.Max - range.Min, full);

    /// <summary>Rounds a range to whole turns.</summary>
    /// <remarks>
    /// <para>Purpose: A view settles on whole turns after a zoom or a drag. JavaScript's rounding takes a half up, so a half is rounded away from zero, which is the same for the positive turns used here.</para>
    /// <para>When to use: After each zoom or pan.</para>
    /// <para>Expected outcome: A range with whole ends, at least <see cref="MinZoomSpanTurns"/> wide unless the full range is narrower.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="range">The range to settle.</param>
    /// <param name="full">The widest range.</param>
    /// <returns>The whole-turn range.</returns>
    public static TurnRange WholeTurnRange(TurnRange range, TurnRange full)
    {
        double fullSpan = full.Max - full.Min;
        double span = Math.Min(fullSpan, Math.Max(MinZoomSpanTurns, Math.Round(range.Max - range.Min, MidpointRounding.AwayFromZero)));
        double min = Math.Min(Math.Max(Math.Round(range.Min, MidpointRounding.AwayFromZero), full.Min), full.Max - span);
        return new TurnRange(min, min + span);
    }

    /// <summary>Places a span inside the full range.</summary>
    /// <remarks>
    /// <para>Purpose: The one clamp of zoom and pan.</para>
    /// <para>When to use: By <see cref="ZoomedTurnRange"/> and <see cref="PannedTurnRange"/>.</para>
    /// <para>Expected outcome: A range of the given span that lies inside the full range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static TurnRange Clamped(double min, double span, TurnRange full)
    {
        double left = Math.Min(Math.Max(min, full.Min), full.Max - span);
        return new TurnRange(left, left + span);
    }
}
