using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Map;

/// <summary>How strong the weather effects are at a zoom.</summary>
/// <remarks>
/// <para>Purpose: The effects are strongest close up and stay readable from far away, so their strengths follow how many hexes fit across the view.</para>
/// <para>When to use: Each time the camera moves.</para>
/// <para>Expected outcome: Smooth strengths from 0 to 1.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class WeatherZoom
{
    /// <summary>The hexes across at which the effects reach full strength.</summary>
    public const double FullHexes = 7.0;

    /// <summary>The ground treatment's strength at the widest zoom.</summary>
    public const double GroundFloor = 0.75;

    /// <summary>The cloud decks' strength at the widest zoom.</summary>
    public const double CloudFloor = 0.15;

    /// <summary>The closeness at which the moving effects start: the heat shimmer and the cloud drift.</summary>
    public const double MotionStart = 0.86;

    /// <summary>The closeness at which falling rain, snow and rubble smoke start, a little wider than <see cref="MotionStart"/>.</summary>
    public const double FallStart = 0.80;

    /// <summary>Gives how many hexes fit across the view at the point the camera looks at.</summary>
    /// <remarks>
    /// <para>Purpose: The zoom measure.</para>
    /// <para>When to use: By <see cref="Closeness"/>.</para>
    /// <para>Expected outcome: A count that grows with the distance and with the window's aspect.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from what it looks at.</param>
    /// <param name="aspect">The view's width over its height.</param>
    public static double HexesAcross(double distance, double aspect) =>
        2.0 * distance * Math.Tan(CameraPose.FieldOfViewDegrees * Math.PI / 360.0) * aspect / MapScale.CellSpanUnits;

    /// <summary>Gives how close the camera is, from 0 at the widest zoom to 1 at seven hexes across or fewer.</summary>
    /// <remarks>
    /// <para>Purpose: <c>k = ln(Hmax / H) / ln(Hmax / 7)</c>, limited to 0 to 1.</para>
    /// <para>When to use: Before the strengths below.</para>
    /// <para>Expected outcome: 1 at every zoom of a map whose widest view shows seven hexes or fewer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="maxDistance">The map's largest camera distance.</param>
    /// <param name="aspect">The view's width over its height.</param>
    public static double Closeness(double distance, double maxDistance, double aspect)
    {
        double widest = HexesAcross(maxDistance, aspect);
        return widest <= FullHexes ? 1.0 : Math.Clamp(Math.Log(widest / HexesAcross(distance, aspect)) / Math.Log(widest / FullHexes), 0.0, 1.0);
    }

    /// <summary>Gives the strength of the ground and model treatment.</summary>
    /// <param name="closeness">The closeness, from 0 to 1.</param>
    public static double GroundStrength(double closeness) => GroundFloor + ((1.0 - GroundFloor) * closeness);

    /// <summary>Gives the strength of the cloud decks.</summary>
    /// <param name="closeness">The closeness, from 0 to 1.</param>
    public static double CloudStrength(double closeness) => CloudFloor + ((1.0 - CloudFloor) * closeness);

    /// <summary>Gives the strength of the heat shimmer and the cloud drift.</summary>
    /// <param name="closeness">The closeness, from 0 to 1.</param>
    public static double MotionStrength(double closeness) => Math.Clamp((closeness - MotionStart) / (1.0 - MotionStart), 0.0, 1.0);

    /// <summary>Gives the strength of the falling rain and snow and of the rubble smoke.</summary>
    /// <param name="closeness">The closeness, from 0 to 1.</param>
    public static double FallStrength(double closeness) => Math.Clamp((closeness - FallStart) / (1.0 - FallStart), 0.0, 1.0);
}
