namespace AgentWars.Presentation.Names;

/// <summary>How the engine's text is sized so that a name is sharp on the screen.</summary>
/// <remarks>
/// <para>Purpose: A measurement on the engine's labels found that a font drawn at twice its size with a linear filter and no mipmaps reads best (a contrast of 11.5 for a 13 pixel name, against 5.2 at the final size). The font size, the letter spacing, the halo and the pixel size of a label are therefore twice the screen's, and the label is drawn at half its pixel size. These functions give those numbers, so that they are tested apart from the engine.</para>
/// <para>When to use: When a label is made or its style changes.</para>
/// <para>Expected outcome: Whole numbers for the engine's integer properties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class NameTextSize
{
    /// <summary>The factor between the engine's text and the screen's.</summary>
    /// <remarks>
    /// <para>Purpose: The font is made twice as large as its screen size.</para>
    /// <para>When to use: By every function below.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int Scale = 2;

    /// <summary>Gives the font size of a style in the engine.</summary>
    /// <remarks>
    /// <para>Purpose: Twice the style's size, rounded to a whole pixel.</para>
    /// <para>When to use: For a label's font size.</para>
    /// <para>Expected outcome: 26 for a size of 13, 39 for 19.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The style.</param>
    public static int FontSize(PlaceNameStyle style) => (int)Math.Round(style.SizePx * Scale, MidpointRounding.AwayFromZero);

    /// <summary>Gives the extra space after each letter, in whole pixels at the engine's size.</summary>
    /// <remarks>
    /// <para>Purpose: The engine's spacing is a whole number of pixels, so it is rounded at twice the style's size, which halves the error that rounding at the final size would make.</para>
    /// <para>When to use: For the letter spacing of a font variation.</para>
    /// <para>Expected outcome: The style's spacing in em times its size times 2, rounded. 13 for a continent of 18 px.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The style.</param>
    public static int LetterSpacing(PlaceNameStyle style) => (int)Math.Round(style.LetterSpacingEm * style.SizePx * Scale, MidpointRounding.AwayFromZero);

    /// <summary>Gives the outline size that makes a halo, in whole pixels at the engine's size.</summary>
    /// <remarks>
    /// <para>Purpose: The reference strokes its halo with a line as wide as the halo width, centered on the letters' edge. The engine's outline lies wholly outside the letters, so the halo width at twice the size reaches the full halo width beyond the letters on the screen, which keeps the letters readable over lines and trees.</para>
    /// <para>When to use: For a label's outline size.</para>
    /// <para>Expected outcome: 4 for a halo of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="style">The style.</param>
    public static int Outline(PlaceNameStyle style) => (int)Math.Round(style.HaloWidthPx * Scale, MidpointRounding.AwayFromZero);

    /// <summary>Gives the pixel size of a fixed-size label.</summary>
    /// <remarks>
    /// <para>Purpose: With a fixed size, one pixel of the label is this many world units at a distance of 1. The screen is <c>2 tan(fov / 2)</c> units high at that distance, so one font pixel covers one screen pixel when this is that over the viewport's height, and half of it for a font of twice the size.</para>
    /// <para>When to use: When the viewport's height or the field of view changes.</para>
    /// <para>Expected outcome: A small positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fovDegrees">The camera's vertical field of view.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public static double PixelSize(double fovDegrees, double viewportHeight) => 2.0 * Math.Tan(fovDegrees * Math.PI / 360.0) / Math.Max(1.0, viewportHeight) / Scale;

    /// <summary>Gives a shift on the screen in the engine's label pixels.</summary>
    /// <remarks>
    /// <para>Purpose: A label's offset is in its own pixels, which are half a screen pixel.</para>
    /// <para>When to use: For the offset of a shifted name.</para>
    /// <para>Expected outcome: Twice the screen pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screenPixels">The shift on the screen.</param>
    public static double Offset(double screenPixels) => screenPixels * Scale;
}
