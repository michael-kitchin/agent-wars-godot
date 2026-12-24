namespace AgentWars.Presentation.Surface;

/// <summary>The world units of the 3D map.</summary>
/// <remarks>
/// <para>Purpose: One unit is a tenth of the average width of the hexes on a map, so a hex is about 10 units wide at every resolution. The camera, the coins and the trees then use the same numbers on every map and in battles.</para>
/// <para>When to use: When laying out a frame, and for sizes of things that stand on the ground.</para>
/// <para>Expected outcome: Units per kilometer for each resolution from 1 to 6.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MapScale
{
    /// <summary>The Earth's mean radius in kilometers.</summary>
    /// <remarks>
    /// <para>Purpose: Turns plane units on a globe of radius 1 into kilometers.</para>
    /// <para>When to use: When working out units per plane unit.</para>
    /// <para>Expected outcome: 6371.0088.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double EarthRadiusKilometers = 6371.0088;

    /// <summary>The width of every hex of a frame in world units, whatever its resolution.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's cell is as wide as a strategic hex of the world map, so things that stand on a battle's cells are sized from it.</para>
    /// <para>When to use: For sizes in a battle that must follow its cells.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double CellSpanUnits = 10.0;

    /// <summary>The average hex width, flat side to flat side, for resolutions 1 to 6.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the scale.</para>
    /// <para>When to use: By <see cref="UnitsPerKilometer"/>.</para>
    /// <para>Expected outcome: 836.7, 316.1, 119.5, 45.2, 17.07 and 6.45 kilometers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly double[] HexWidthKilometers = [836.7, 316.1, 119.5, 45.2, 17.07, 6.45];

    /// <summary>Gives the world units that one kilometer takes on a map.</summary>
    /// <remarks>
    /// <para>Purpose: 10 divided by the average hex width of the resolution.</para>
    /// <para>When to use: With the strategic resolution for a map and the tactical one for a battle.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// </remarks>
    /// <param name="resolution">The H3 resolution, from 1 to 6.</param>
    /// <exception cref="ArgumentOutOfRangeException">The resolution is outside 1 to 6.</exception>
    public static double UnitsPerKilometer(int resolution)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(resolution, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(resolution, HexWidthKilometers.Length);
        return 10.0 / HexWidthKilometers[resolution - 1];
    }
}
