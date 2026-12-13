using AgentWars.Core.Logging;

namespace AgentWars.Core.Briefings.Map;

/// <summary>Longitude arithmetic on the circle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>longitudeCircle.ts</c>. A patch that crosses the antimeridian must still sort west to east.</para>
/// <para>When to use: By the grid projection.</para>
/// <para>Expected outcome: Wrapped differences and a circular mean, with the reference's arithmetic.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LongitudeCircle
{
    /// <summary>Wraps a longitude difference into the half-open range from -180 exclusive to 180 inclusive.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a difference across the antimeridian small.</para>
    /// <para>When to use: Before comparing longitudes around a center.</para>
    /// <para>Expected outcome: A value above -180 and at most 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The difference in degrees.</param>
    public static double WrapDelta(double delta)
    {
        double wrapped = delta;
        while (wrapped > 180)
        {
            wrapped -= 360;
        }

        while (wrapped <= -180)
        {
            wrapped += 360;
        }

        return wrapped;
    }

    /// <summary>Finds the circular mean of some longitudes.</summary>
    /// <remarks>
    /// <para>Purpose: A plain mean is wrong for longitudes that straddle the antimeridian.</para>
    /// <para>When to use: To find the center of a patch.</para>
    /// <para>Expected outcome: The mean direction in degrees, or 0 for no longitudes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="longitudes">The longitudes in degrees.</param>
    public static double CircularMean(IReadOnlyList<double> longitudes)
    {
        ArgumentNullException.ThrowIfNull(longitudes);
        GameLog.Trace("Taking the circular mean of {0} longitudes", longitudes.Count);
        if (longitudes.Count == 0)
        {
            return 0;
        }

        double sumX = 0;
        double sumY = 0;
        foreach (double longitude in longitudes)
        {
            double radians = longitude * Math.PI / 180;
            sumX += Math.Cos(radians);
            sumY += Math.Sin(radians);
        }

        return Math.Atan2(sumY / longitudes.Count, sumX / longitudes.Count) * 180 / Math.PI;
    }
}
