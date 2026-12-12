namespace AgentWars.Presentation.Surface;

/// <summary>Where a coin sits above the ground.</summary>
/// <remarks>
/// <para>Purpose: A coin has a radius of 1.6 units and a thickness of 0.35, and its underside hovers 1.7 units above the highest ground within its radius, so that relief cannot hide its center. The height changes with the exaggeration, because the ground does.</para>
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
    /// <para>Purpose: Keeps the coin readable over relief.</para>
    /// <para>When to use: By <see cref="UndersideHeight"/>.</para>
    /// <para>Expected outcome: 1.7.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double Hover = 1.7;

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
    public static double UndersideHeight(DrawnGround ground, double x, double z) => ground.HighestWithin(x, z, Radius) + Hover;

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
    public static double CenterHeight(DrawnGround ground, double x, double z) => UndersideHeight(ground, x, z) + (Thickness / 2.0);
}
