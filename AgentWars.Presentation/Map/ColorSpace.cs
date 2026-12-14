namespace AgentWars.Presentation.Map;

/// <summary>Converts between sRGB and linear light.</summary>
/// <remarks>
/// <para>Purpose: The engine lights and blends in linear light, so the light's numbers, the contrast tests and the lit colors of the map all need the same two conversions.</para>
/// <para>When to use: Wherever a color is mixed, lit or compared the way the engine draws it.</para>
/// <para>Expected outcome: Channel values from 0 to 1, in either space.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ColorSpace
{
    /// <summary>Converts one sRGB channel to linear light.</summary>
    /// <remarks>
    /// <para>Purpose: The standard sRGB decoding curve.</para>
    /// <para>When to use: Before mixing or lighting a color.</para>
    /// <para>Expected outcome: A linear value from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The sRGB channel from 0 to 1.</param>
    public static double SrgbToLinear(double value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    /// <summary>Converts one linear channel to sRGB.</summary>
    /// <remarks>
    /// <para>Purpose: The standard sRGB encoding curve, for values that the engine takes as sRGB colors.</para>
    /// <para>When to use: After mixing or lighting a color, and for a light's color.</para>
    /// <para>Expected outcome: An sRGB value from 0 to 1 for a linear value from 0 to 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The linear channel.</param>
    public static double LinearToSrgb(double value) => value <= 0.0031308 ? value * 12.92 : (1.055 * Math.Pow(value, 1.0 / 2.4)) - 0.055;
}
