namespace AgentWars.Presentation.Names;

/// <summary>Places the city names of the detail view.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>scheduleCityStyleLabelJob</c> and <c>flushCityStyleLabelJobs</c> of the reference's <c>tacticalCityOverlays.ts</c>. A name sits above the middle of its cell, lifted by a share of the cell's size, and moves down in steps of 17 pixels while it meets a name placed before it, at most eight times.</para>
/// <para>When to use: First in every frame of names, because city names are never moved.</para>
/// <para>Expected outcome: The names, from the top of the view down.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CityNamePlacement
{
    /// <summary>How far down a name steps when it meets another, in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: <c>TACTICAL_MAP_OVERLAY_CITY_LABEL_COLLISION_STEP_PX</c>.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CollisionStepPx = 17.0;

    /// <summary>How many times a name steps down at most.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's guard of 8.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: 8.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int MaxSteps = 8;

    /// <summary>Gives the text size of a city name in pixels.</summary>
    /// <remarks>
    /// <para>Purpose: The width of the city's cell times 0.165, between 14 and 23.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A size from 14 to 23.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The cell's width on the screen.</param>
    public static double FontSize(double span) => Math.Max(14.0, Math.Min(23.0, span * 0.165));

    /// <summary>Gives the factor that Electron scales its strokes and lifts with.</summary>
    /// <remarks>
    /// <para>Purpose: Port of <c>getMapZoomStrokeScale</c>: 1.22 at zoom 2, falling by 0.04 for each zoom, from 0.88 to 1.22.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A number from 0.88 to 1.22.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zoom">The map's zoom.</param>
    public static double StrokeScale(double zoom) => Math.Max(0.88, Math.Min(1.22, 1.22 - ((zoom - 2) * (0.32 / 8))));

    /// <summary>Places the city names.</summary>
    /// <remarks>
    /// <para>Purpose: Port of the placement. The jobs are sorted by y, then x. Each steps down while its box meets a placed box, which are kept one pixel wider and two pixels taller than the names.</para>
    /// <para>When to use: Once a frame in the detail view.</para>
    /// <para>Expected outcome: One drawn name for each spot, in sorted order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spots">The explored named cells near the view.</param>
    /// <param name="zoom">The map's zoom.</param>
    /// <param name="measure">Gives a text's width in pixels at a size.</param>
    public static IReadOnlyList<DrawnPlaceName> Place(IReadOnlyList<CityNameSpot> spots, double zoom, Func<string, PlaceNameStyle, double> measure)
    {
        double scale = StrokeScale(zoom);
        var jobs = spots.Select(spot =>
        {
            double lift = ((spot.Span * 0.155) + (18.0 * scale)) * 0.5;
            return (spot.Key, spot.Text, X: spot.X, Y: spot.Y - lift, Size: FontSize(spot.Span), CellY: spot.Y);
        }).OrderBy(job => job.Y).ThenBy(job => job.X).ToList();
        var placed = new List<(double Left, double Right, double Top, double Bottom)>();
        var names = new List<DrawnPlaceName>(jobs.Count);
        foreach ((string key, string text, double x, double jobY, double size, double cellY) in jobs)
        {
            var style = new PlaceNameStyle(size, 600, false, 0, 2, false, Heavy: true);
            double width = measure(text, style);
            double y = jobY;
            for (int step = 0; step < MaxSteps; step++)
            {
                double left = x - (width * 0.5);
                double right = x + (width * 0.5);
                double top = y - (size * 0.5);
                double bottom = y + (size * 0.5);
                if (!placed.Any(r => !(right < r.Left || left > r.Right || bottom < r.Top || top > r.Bottom)))
                {
                    break;
                }

                y += CollisionStepPx;
            }

            names.Add(new DrawnPlaceName { Key = $"city:{key}", Kind = null, Text = text, X = x, Y = y, Width = width, Height = size, Style = style, Opacity = 1.0, OriginX = x, OriginY = cellY });
            placed.Add((x - (width * 0.5) - 1, x + (width * 0.5) + 1, y - (size * 0.5) - 2, y + (size * 0.5) + 2));
        }

        return names;
    }
}
