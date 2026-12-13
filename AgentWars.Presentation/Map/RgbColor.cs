using System.Globalization;

namespace AgentWars.Presentation.Map;

/// <summary>An opaque color with no engine type.</summary>
/// <remarks>
/// <para>Purpose: Lets the presentation project describe colors without referencing Godot.</para>
/// <para>When to use: In cell looks and palettes.</para>
/// <para>Expected outcome: A value that compares by its three bytes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="R">The red byte.</param>
/// <param name="G">The green byte.</param>
/// <param name="B">The blue byte.</param>
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    /// <summary>Reads a color from six hex digits.</summary>
    /// <remarks>
    /// <para>Purpose: Writes palettes as the designers do, such as <c>115E59</c>.</para>
    /// <para>When to use: For constants.</para>
    /// <para>Expected outcome: The color.</para>
    /// <para>Exceptions: <see cref="FormatException"/> when the text is not six hex digits.</para>
    /// </remarks>
    /// <param name="hex">Six hex digits, with no leading <c>#</c>.</param>
    public static RgbColor FromHex(string hex)
    {
        if (hex.Length != 6)
        {
            throw new FormatException($"'{hex}' is not six hex digits.");
        }

        return new RgbColor(
            byte.Parse(hex.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            byte.Parse(hex.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            byte.Parse(hex.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
    }

    /// <summary>Gives the color's relative luminance.</summary>
    /// <remarks>
    /// <para>Purpose: The measure that contrast ratios use (WCAG 2.x), from the sRGB bytes.</para>
    /// <para>When to use: To compare how far apart two colors read.</para>
    /// <para>Expected outcome: A number from 0 for black to 1 for white.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double RelativeLuminance()
    {
        static double Linear(byte channel)
        {
            double value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(R)) + (0.7152 * Linear(G)) + (0.0722 * Linear(B));
    }

    /// <summary>Gives the contrast ratio of two colors.</summary>
    /// <remarks>
    /// <para>Purpose: The ratio of the lighter luminance plus 0.05 to the darker one plus 0.05.</para>
    /// <para>When to use: To keep two colors easy to tell apart.</para>
    /// <para>Expected outcome: A number from 1 for equal colors to 21 for black against white. It does not depend on the order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="a">The first color.</param>
    /// <param name="b">The second color.</param>
    public static double Contrast(RgbColor a, RgbColor b)
    {
        double first = a.RelativeLuminance();
        double second = b.RelativeLuminance();
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }
}
