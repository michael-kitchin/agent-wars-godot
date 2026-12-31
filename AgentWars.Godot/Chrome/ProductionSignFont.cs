using System.Globalization;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A one-glyph font that draws the production sign, two crossed hammers, in the client's own colors.</summary>
/// <remarks>
/// <para>Purpose: The sign (U+2692) used to come from the system's emoji font, which draws it with bright yellow handles and pale heads, and differently on each system. The owner asked for wood-toned handles and darker gray heads everywhere the sign shows, and the sign sits inside text in many places, so a font is the one place that reaches all of them.</para>
/// <para>When to use: As the first fallback of every interface font (<see cref="ChromeTheme"/>). The interface's system faces have no such glyph, so the text server takes it from here before it asks the system.</para>
/// <para>Expected outcome: A bitmap font with a color glyph that scales to any size. A color glyph keeps its own colors under a label's font color, as an emoji does.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ProductionSignFont
{
    /// <summary>The sign's code point.</summary>
    public const int Sign = 0x2692;

    /// <summary>The wood of the handles.</summary>
    public const string HandleColor = "#A0662F";

    /// <summary>The outline of the handles.</summary>
    public const string HandleEdge = "#3A2413";

    /// <summary>The gray of the hammer heads.</summary>
    public const string HeadColor = "#6B7178";

    /// <summary>The outline of the hammer heads.</summary>
    public const string HeadEdge = "#1C1E21";

    /// <summary>The size in pixels at which the glyph is drawn, and from which it scales.</summary>
    private const int BaseSize = 64;

    /// <summary>How large the drawing is beside the font size, to match the emoji it replaces.</summary>
    private const float DrawnShare = 1.15f;

    /// <summary>The font, made on first use.</summary>
    private static readonly Lazy<FontFile> Made = new(Make);

    /// <summary>Gets the font.</summary>
    public static FontFile Font => Made.Value;

    /// <summary>Gives the drawing of the sign.</summary>
    /// <remarks>
    /// <para>Purpose: Two hammers crossed at their handles, with the handles' ends at the lower corners and the heads at the upper corners, drawn in a 32 by 32 box with dark outlines as the emoji has.</para>
    /// <para>When to use: By <see cref="Make"/>, and by tests that check the colors.</para>
    /// <para>Expected outcome: An SVG document of <paramref name="px"/> pixels a side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="px">The side in pixels.</param>
    /// <returns>The SVG text.</returns>
    public static string Svg(int px)
    {
        const string handle = "<rect x=\"13.6\" y=\"8\" width=\"4.8\" height=\"22\" rx=\"2.2\"/>";
        const string head = "<rect x=\"8\" y=\"1.8\" width=\"16\" height=\"8.4\" rx=\"2\"/>";
        string side = px.ToString(CultureInfo.InvariantCulture);
        return string.Concat(
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 32 32\" width=\"{side}\" height=\"{side}\" stroke-width=\"1.5\" stroke-linejoin=\"round\">",
            $"<g fill=\"{HandleColor}\" stroke=\"{HandleEdge}\"><g transform=\"rotate(-45 16 16)\">{handle}</g><g transform=\"rotate(45 16 16)\">{handle}</g></g>",
            $"<g fill=\"{HeadColor}\" stroke=\"{HeadEdge}\"><g transform=\"rotate(-45 16 16)\">{head}</g><g transform=\"rotate(45 16 16)\">{head}</g></g>",
            "</svg>");
    }

    /// <summary>Builds the font.</summary>
    /// <remarks>
    /// <para>Purpose: A bitmap font whose glyph index is the code point. Its ascent and descent are below those of the interface's faces, so a line that holds the sign is no taller.</para>
    /// <para>When to use: Once, by <see cref="Font"/>.</para>
    /// <para>Expected outcome: The font, with mipmaps for small and far signs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The font.</returns>
    private static FontFile Make()
    {
        var image = new Image();
        image.LoadSvgFromString(Svg(BaseSize));
        image.Convert(Image.Format.Rgba8);
        var size = new Vector2I(BaseSize, 0);
        var font = new FontFile
        {
            FixedSize = BaseSize,
            FixedSizeScaleMode = TextServer.FixedSizeScaleMode.Enabled,
            GenerateMipmaps = true,
            Antialiasing = TextServer.FontAntialiasing.Gray,
        };
        font.SetCacheAscent(0, BaseSize, BaseSize * 0.9f);
        font.SetCacheDescent(0, BaseSize, BaseSize * 0.2f);
        font.SetTextureImage(0, size, 0, image);
        GC.KeepAlive(image);
        font.SetGlyphTextureIdx(0, size, Sign, 0);
        font.SetGlyphUVRect(0, size, Sign, new Rect2(0f, 0f, BaseSize, BaseSize));
        font.SetGlyphSize(0, size, Sign, new Vector2(BaseSize * DrawnShare, BaseSize * DrawnShare));
        font.SetGlyphOffset(0, size, Sign, new Vector2(BaseSize * 0.04f, -BaseSize * 0.96f));
        font.SetGlyphAdvance(0, BaseSize, Sign, new Vector2(BaseSize * 1.26f, 0f));
        return font;
    }
}
