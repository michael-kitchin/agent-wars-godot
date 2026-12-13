namespace AgentWars.Presentation.Map;

/// <summary>Small helpers shared by the projections.</summary>
/// <remarks>
/// <para>Purpose: Keeps the degree and radian conversions and the longitude wrap in one place.</para>
/// <para>When to use: By the projection classes only.</para>
/// <para>Expected outcome: Plain double math.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CylindricalMath
{
    /// <summary>Converts degrees to radians.</summary>
    /// <remarks>
    /// <para>Purpose: The projections' formulas are in radians.</para>
    /// <para>When to use: On every input.</para>
    /// <para>Expected outcome: The angle in radians.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="degrees">The angle in degrees.</param>
    public static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

    /// <summary>Converts radians to degrees.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="ToRadians"/>.</para>
    /// <para>When to use: On every output.</para>
    /// <para>Expected outcome: The angle in degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="radians">The angle in radians.</param>
    public static double ToDegrees(double radians) => radians * 180.0 / Math.PI;

    /// <summary>Wraps a longitude into -180 to 180.</summary>
    /// <remarks>
    /// <para>Purpose: <c>Unproject</c> returns a longitude in the standard range, whatever the plane X.</para>
    /// <para>When to use: On every inverse.</para>
    /// <para>Expected outcome: A value from -180 to 180, where 180 stays 180.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="degrees">The longitude in degrees.</param>
    public static double WrapLongitude(double degrees)
    {
        if (degrees is >= -180.0 and <= 180.0)
        {
            return degrees;
        }

        double wrapped = degrees - (360.0 * Math.Floor((degrees + 180.0) / 360.0));
        return wrapped;
    }
}
