namespace AgentWars.Presentation.Surface;

/// <summary>Where a coin sits above the ground.</summary>
/// <remarks>
/// <para>Purpose: A coin has a radius of 1.6 units and a thickness of 0.35. The coin of a unit hovers 6.6 units above the highest ground within its radius, so that relief cannot hide its center and its stem has room to show. The sample coins of the map proof and of battles have no stem and hover 1.7 units. The height changes with the exaggeration, because the ground does.</para>
/// <para>When to use: When placing or redrawing a coin.</para>
/// <para>Expected outcome: A height in world units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TokenPlacement
{
    /// <summary>The coin's radius in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the size of a coin and the circle that sets its height.</para>
    /// <para>When to use: By <see cref="UndersideHeight"/> and the layer.</para>
    /// <para>Expected outcome: 1.6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Radius = 1.6;

    /// <summary>The coin's thickness in world units.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the coin's height above its underside.</para>
    /// <para>When to use: By <see cref="CenterHeight"/> and the layer.</para>
    /// <para>Expected outcome: 0.35.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Thickness = 0.35;

    /// <summary>How far the coin's underside hovers above the highest ground under it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the coin of a unit readable over relief, with room under it for its stem. It rose from 1.7 when coins got a stem.</para>
    /// <para>When to use: By <see cref="UndersideHeight(DrawnGround, double, double)"/>.</para>
    /// <para>Expected outcome: 3.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Hover = 6.6;

    /// <summary>How far the sample coins' undersides hover above the highest ground under them.</summary>
    /// <remarks>
    /// <para>Purpose: The sample coins of the map proof and of battles have no stem, so they keep the earlier, lower hover.</para>
    /// <para>When to use: By the sample coin layer, as the hover argument of <see cref="UndersideHeight(DrawnGround, double, double, double)"/>.</para>
    /// <para>Expected outcome: 1.7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SampleHover = 1.7;

    /// <summary>Gives the height of a coin's underside.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the hover rule.</para>
    /// <para>When to use: When placing a coin.</para>
    /// <para>Expected outcome: The highest ground within the radius plus the hover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin.</param>
    /// <param name="z">The world Z of the coin.</param>
    public static double UndersideHeight(DrawnGround ground, double x, double z) => UndersideHeight(ground, x, z, Hover);

    /// <summary>Gives the height of a coin's underside for a given hover.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the hover rule with the hover of the coin's kind.</para>
    /// <para>When to use: When placing a coin whose hover is not <see cref="Hover"/>, such as a sample coin.</para>
    /// <para>Expected outcome: The highest ground within the radius plus the hover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin.</param>
    /// <param name="z">The world Z of the coin.</param>
    /// <param name="hover">The hover.</param>
    public static double UndersideHeight(DrawnGround ground, double x, double z, double hover) => ground.HighestWithin(x, z, Radius) + hover;

    /// <summary>Gives the height of a coin's center.</summary>
    /// <remarks>
    /// <para>Purpose: Half the thickness above the underside.</para>
    /// <para>When to use: For visibility tests and placement.</para>
    /// <para>Expected outcome: The height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin.</param>
    /// <param name="z">The world Z of the coin.</param>
    public static double CenterHeight(DrawnGround ground, double x, double z) => CenterHeight(ground, x, z, Hover);

    /// <summary>Gives the height of a coin's center for a given hover.</summary>
    /// <remarks>
    /// <para>Purpose: Half the thickness above the underside.</para>
    /// <para>When to use: For a coin whose hover is not <see cref="Hover"/>.</para>
    /// <para>Expected outcome: The height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="x">The world X of the coin.</param>
    /// <param name="z">The world Z of the coin.</param>
    /// <param name="hover">The hover.</param>
    public static double CenterHeight(DrawnGround ground, double x, double z, double hover) => UndersideHeight(ground, x, z, hover) + (Thickness / 2.0);
}
