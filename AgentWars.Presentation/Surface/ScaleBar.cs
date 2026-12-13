using System.Globalization;

namespace AgentWars.Presentation.Surface;

/// <summary>The two lines of the map's scale, metric over imperial.</summary>
/// <remarks>
/// <para>Purpose: Holds the text and the pixel width of each line, as the reference's scale control draws them.</para>
/// <para>When to use: Made by <see cref="ScaleBars.Of"/>.</para>
/// <para>Expected outcome: Each width is at most the longest the bar may be.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MetricText">The text of the metric line, such as "200 km".</param>
/// <param name="MetricWidth">The pixel width of the metric line.</param>
/// <param name="ImperialText">The text of the imperial line, such as "100 mi".</param>
/// <param name="ImperialWidth">The pixel width of the imperial line.</param>
public readonly record struct ScaleBar(string MetricText, int MetricWidth, string ImperialText, int ImperialWidth);

/// <summary>Works out the map's scale lines.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's scale control, which is Leaflet's: the longest line of at most 100 pixels that stands for a round distance, in kilometers or meters over miles or feet.</para>
/// <para>When to use: Each time the camera moves.</para>
/// <para>Expected outcome: Two lines with round distances.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScaleBars
{
    /// <summary>The longest a line may be, in pixels.</summary>
    public const int MaxWidth = 100;

    private const double FeetPerMeter = 3.2808399;

    private const double FeetPerMile = 5280.0;

    /// <summary>Gives the scale lines for a ground distance per pixel.</summary>
    /// <remarks>
    /// <para>Purpose: Leaflet's rule: round the longest distance down to 1, 2, 3, 5 or 10 times a power of ten, and size the line by its share of that distance.</para>
    /// <para>When to use: To draw the scale.</para>
    /// <para>Expected outcome: Texts such as "500 m", "2 km", "300 ft" and "50 mi". An unusable value gives an empty bar.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="metersPerPixel">The ground distance that one pixel covers.</param>
    public static ScaleBar Of(double metersPerPixel)
    {
        if (!(metersPerPixel > 0.0) || double.IsInfinity(metersPerPixel))
        {
            return new ScaleBar(string.Empty, 0, string.Empty, 0);
        }

        double maxMeters = metersPerPixel * MaxWidth;
        double meters = Round(maxMeters);
        string metric = meters < 1000.0 ? string.Create(CultureInfo.InvariantCulture, $"{meters:0} m") : string.Create(CultureInfo.InvariantCulture, $"{meters / 1000.0:0} km");
        int metricWidth = Width(meters / maxMeters);
        double maxFeet = maxMeters * FeetPerMeter;
        if (maxFeet > FeetPerMile)
        {
            double miles = Round(maxFeet / FeetPerMile);
            return new ScaleBar(metric, metricWidth, string.Create(CultureInfo.InvariantCulture, $"{miles:0} mi"), Width(miles * FeetPerMile / maxFeet));
        }

        double feet = Round(maxFeet);
        return new ScaleBar(metric, metricWidth, string.Create(CultureInfo.InvariantCulture, $"{feet:0} ft"), Width(feet / maxFeet));
    }

    private static int Width(double ratio) => (int)Math.Round(MaxWidth * ratio, MidpointRounding.AwayFromZero);

    private static double Round(double number)
    {
        double power = Math.Pow(10.0, Math.Floor(Math.Log10(number)));
        double digit = number / power;
        double step = digit >= 10.0 ? 10.0 : digit >= 5.0 ? 5.0 : digit >= 3.0 ? 3.0 : digit >= 2.0 ? 2.0 : 1.0;
        return power * step;
    }
}
