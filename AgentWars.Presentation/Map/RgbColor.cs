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
}
