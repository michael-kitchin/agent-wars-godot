namespace AgentWars.Presentation.Map;

/// <summary>Blends and compares colors the way the engine draws them.</summary>
/// <remarks>
/// <para>Purpose: The engine mixes colors in linear light, not in sRGB, so a line at half opacity over the ground is lighter than a mix of the bytes would say. The contrast rules for the lines of the map test the colors that reach the screen, and this gives them.</para>
/// <para>When to use: In tests and tools that judge how a mark reads against the ground.</para>
/// <para>Expected outcome: Colors in bytes, and a color distance in CIE76 units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ColorBlend
{
    /// <summary>Gives the color of a mark drawn over the ground at an opacity.</summary>
    /// <remarks>
    /// <para>Purpose: Mixes the linear values of the two colors and converts the result back to bytes.</para>
    /// <para>When to use: Before taking a contrast ratio or a color distance of a translucent mark.</para>
    /// <para>Expected outcome: The ground at opacity 0 and the mark at opacity 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The color underneath.</param>
    /// <param name="mark">The color drawn over it.</param>
    /// <param name="opacity">The mark's opacity, from 0 to 1.</param>
    public static RgbColor Over(RgbColor ground, RgbColor mark, double opacity) => new(
        Channel(ground.R, mark.R, opacity),
        Channel(ground.G, mark.G, opacity),
        Channel(ground.B, mark.B, opacity));

    /// <summary>Gives the CIE76 distance between two colors.</summary>
    /// <remarks>
    /// <para>Purpose: The straight distance in CIE Lab, with the D65 white point. It is a plain measure of how far apart two colors look, and enough to keep two kinds of line from passing for each other.</para>
    /// <para>When to use: To compare the cores of two kinds of line.</para>
    /// <para>Expected outcome: 0 for equal colors, and about 100 between black and white. It does not depend on the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first color.</param>
    /// <param name="b">The second color.</param>
    public static double Distance(RgbColor a, RgbColor b)
    {
        (double l1, double a1, double b1) = Lab(a);
        (double l2, double a2, double b2) = Lab(b);
        return Math.Sqrt(((l1 - l2) * (l1 - l2)) + ((a1 - a2) * (a1 - a2)) + ((b1 - b2) * (b1 - b2)));
    }

    /// <summary>Mixes one channel in linear light.</summary>
    /// <remarks>
    /// <para>Purpose: The per-channel step of <see cref="Over"/>.</para>
    /// <para>When to use: By <see cref="Over"/>.</para>
    /// <para>Expected outcome: A byte.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The ground's channel.</param>
    /// <param name="mark">The mark's channel.</param>
    /// <param name="opacity">The mark's opacity.</param>
    private static byte Channel(byte ground, byte mark, double opacity)
    {
        double below = ColorSpace.SrgbToLinear(ground / 255.0);
        double above = ColorSpace.SrgbToLinear(mark / 255.0);
        double mixed = below + ((above - below) * opacity);
        return (byte)Math.Clamp(Math.Round(ColorSpace.LinearToSrgb(mixed) * 255.0, MidpointRounding.AwayFromZero), 0, 255);
    }

    /// <summary>Converts a color to CIE Lab.</summary>
    /// <remarks>
    /// <para>Purpose: Lab is where a straight distance is a fair measure of difference.</para>
    /// <para>When to use: By <see cref="Distance"/>.</para>
    /// <para>Expected outcome: Lightness, then the two color axes, under the D65 white point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    private static (double L, double A, double B) Lab(RgbColor color)
    {
        double r = ColorSpace.SrgbToLinear(color.R / 255.0);
        double g = ColorSpace.SrgbToLinear(color.G / 255.0);
        double b = ColorSpace.SrgbToLinear(color.B / 255.0);
        double x = ((0.4124564 * r) + (0.3575761 * g) + (0.1804375 * b)) / 0.95047;
        double y = (0.2126729 * r) + (0.7151522 * g) + (0.0721750 * b);
        double z = ((0.0193339 * r) + (0.1191920 * g) + (0.9503041 * b)) / 1.08883;
        double fx = LabCurve(x);
        double fy = LabCurve(y);
        double fz = LabCurve(z);
        return ((116.0 * fy) - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
    }

    /// <summary>Applies the curve of the Lab conversion.</summary>
    /// <remarks>
    /// <para>Purpose: A cube root with a straight part near black.</para>
    /// <para>When to use: By <see cref="Lab"/>.</para>
    /// <para>Expected outcome: The curved value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">A tristimulus value over its white point.</param>
    private static double LabCurve(double value) => value > 216.0 / 24389.0 ? Math.Cbrt(value) : ((24389.0 / 27.0 * value) + 16.0) / 116.0;
}
