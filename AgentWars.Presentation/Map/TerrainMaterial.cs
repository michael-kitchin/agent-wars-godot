namespace AgentWars.Presentation.Map;

/// <summary>The material of one terrain class on the ground.</summary>
/// <remarks>
/// <para>Purpose: A pattern between a dark and a light color whose mean, in linear light, is the class's palette color. The dark color is the mean times one minus the strength and the light one the mean times one plus the strength, so the two average to the mean exactly. The shader gets the strength, not the two colors, because it varies each cell's own color, which keeps the new-game preview's tinted homes.</para>
/// <para>When to use: By <see cref="TerrainMaterials"/>, the shader's uniforms and the contrast checks.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Pattern">The pattern.</param>
/// <param name="Strength">How far the pattern moves the color, from 0 to 1, in linear light.</param>
/// <param name="Scale">The feature size of the pattern in world units. One tile of the noise covers five times this.</param>
public sealed record TerrainMaterial(GroundPattern Pattern, double Strength, double Scale)
{
    /// <summary>Gives the dark color of the pattern.</summary>
    /// <remarks>
    /// <para>Purpose: The mean times one minus the strength, in linear light.</para>
    /// <para>When to use: By the contrast checks.</para>
    /// <para>Expected outcome: A color darker than the mean.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mean">The class's palette color.</param>
    public RgbColor Dark(RgbColor mean) => Scaled(mean, 1.0 - Strength);

    /// <summary>Gives the light color of the pattern.</summary>
    /// <remarks>
    /// <para>Purpose: The mean times one plus the strength, in linear light, with no channel above 1.</para>
    /// <para>When to use: By the contrast checks.</para>
    /// <para>Expected outcome: A color lighter than the mean.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mean">The class's palette color.</param>
    public RgbColor Light(RgbColor mean) => Scaled(mean, 1.0 + Strength);

    /// <summary>Gives the pattern's color in linear light before it is turned back to bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tests check the average without the rounding of bytes.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The linear channels of the mean times the factor, not clamped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mean">The class's palette color.</param>
    /// <param name="factor">One minus or plus the strength.</param>
    public static (double R, double G, double B) LinearScaled(RgbColor mean, double factor) =>
        (ColorSpace.SrgbToLinear(mean.R / 255.0) * factor, ColorSpace.SrgbToLinear(mean.G / 255.0) * factor, ColorSpace.SrgbToLinear(mean.B / 255.0) * factor);

    /// <summary>Scales a color in linear light and turns it back to bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The shared step of <see cref="Dark"/> and <see cref="Light"/>.</para>
    /// <para>When to use: By them.</para>
    /// <para>Expected outcome: A color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mean">The color.</param>
    /// <param name="factor">The factor.</param>
    private static RgbColor Scaled(RgbColor mean, double factor)
    {
        (double r, double g, double b) = LinearScaled(mean, factor);
        return new RgbColor(Byte(r), Byte(g), Byte(b));
    }

    /// <summary>Turns a linear channel into an sRGB byte.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds and clamps.</para>
    /// <para>When to use: By <see cref="Scaled"/>.</para>
    /// <para>Expected outcome: 0 to 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="linear">The linear value.</param>
    private static byte Byte(double linear) => (byte)Math.Clamp(Math.Round(ColorSpace.LinearToSrgb(Math.Clamp(linear, 0.0, 1.0)) * 255.0, MidpointRounding.AwayFromZero), 0, 255);
}
