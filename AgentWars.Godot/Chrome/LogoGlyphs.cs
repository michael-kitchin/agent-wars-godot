using System.Collections.Immutable;
using AgentWars.Presentation.Splash;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Reads the outlines of a short word from a font.</summary>
/// <remarks>
/// <para>Purpose: The splash letters are built from the font's own outlines, which only the engine can read.</para>
/// <para>When to use: While the splash logo is built.</para>
/// <para>Expected outcome: Plain contours in world units with +Y up, the word centered on X as a centered text mesh is.</para>
/// <para>Exceptions: None. A font that gives no outline gives no contour.</para>
/// </remarks>
internal static class LogoGlyphs
{
    /// <summary>Reads the contours.</summary>
    /// <remarks>
    /// <para>Purpose: Shapes the word, then reads each glyph's outline from the font that the shaping chose for it, so a fallback font would still
    /// give the right outline. <c>TextServer.font_get_glyph_contours</c> returns <c>points</c> (X, Y down, and in Z a <c>ContourPointTag</c>:
    /// on the curve, a conic control point or a cubic control point) and <c>contours</c> (the index of each contour's last point).</para>
    /// <para>When to use: Once, on the main thread.</para>
    /// <para>Expected outcome: One entry for each closed contour.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="font">The font.</param>
    /// <param name="text">The word, on one line.</param>
    /// <param name="fontSize">The size that the outlines are read at.</param>
    /// <param name="pixelSize">The world units of one pixel.</param>
    /// <returns>The contours.</returns>
    public static ImmutableArray<GlyphContour> Read(Font font, string text, int fontSize, float pixelSize)
    {
        TextServer server = TextServerManager.GetPrimaryInterface();
        Rid shaped = server.CreateShapedText();
        try
        {
            // A typed Godot array cannot be disposed, so it is only kept alive until the native call that reads its handle returns.
            global::Godot.Collections.Array<Rid> fonts = font.GetRids();
            server.ShapedTextAddString(shaped, text, fonts, fontSize);
            GC.KeepAlive(fonts);
            global::Godot.Collections.Array<global::Godot.Collections.Dictionary> glyphs = server.ShapedTextGetGlyphs(shaped);
            var contours = ImmutableArray.CreateBuilder<GlyphContour>();
            float pen = 0f;
            float middle = (float)server.ShapedTextGetWidth(shaped) / 2f;
            foreach (global::Godot.Collections.Dictionary found in glyphs)
            {
                using global::Godot.Collections.Dictionary glyph = found;
                Rid glyphFont = glyph["font_rid"].AsRid();
                Vector2 offset = glyph["offset"].AsVector2();
                if (glyphFont.IsValid)
                {
                    var origin = new Vector2(pen + offset.X - middle, offset.Y);
                    contours.AddRange(Contours(server, (glyphFont, glyph["font_size"].AsInt32(), glyph["index"].AsInt32()), origin, pixelSize));
                }

                pen += glyph["advance"].AsSingle();
            }

            return contours.ToImmutable();
        }
        finally
        {
            server.FreeRid(shaped);
        }
    }

    /// <summary>Reads one glyph's contours and places them.</summary>
    /// <remarks>
    /// <para>Purpose: Moves each point by the glyph's place along the line, scales it and turns Y up.</para>
    /// <para>When to use: By <see cref="Read"/> for each glyph.</para>
    /// <para>Expected outcome: The glyph's contours.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="server">The text server.</param>
    /// <param name="glyph">The glyph's font, size and index.</param>
    /// <param name="origin">The glyph's place on the line, in pixels.</param>
    /// <param name="pixelSize">The world units of one pixel.</param>
    /// <returns>The contours.</returns>
    private static List<GlyphContour> Contours(TextServer server, (Rid Font, int Size, int Index) glyph, Vector2 origin, float pixelSize)
    {
        using global::Godot.Collections.Dictionary outline = server.FontGetGlyphContours(glyph.Font, glyph.Size, glyph.Index);
        var contours = new List<GlyphContour>();
        if (!outline.ContainsKey("points"))
        {
            return contours;
        }

        Vector3[] points = outline["points"].AsVector3Array();
        int first = 0;
        foreach (int last in outline["contours"].AsInt32Array())
        {
            var contour = ImmutableArray.CreateBuilder<(double X, double Y, GlyphPointKind Kind)>(last - first + 1);
            for (int index = first; index <= last; index++)
            {
                Vector3 point = points[index];
                contour.Add(((origin.X + point.X) * pixelSize, -(origin.Y + point.Y) * pixelSize, KindOf((TextServer.ContourPointTag)(long)point.Z)));
            }

            contours.Add(new GlyphContour(contour.ToImmutable()));
            first = last + 1;
        }

        return contours;
    }

    /// <summary>Turns the engine's point tag into the plain kind.</summary>
    /// <remarks>
    /// <para>Purpose: The flattening has no engine types.</para>
    /// <para>When to use: By <see cref="Contours"/>.</para>
    /// <para>Expected outcome: The matching kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tag">The engine's tag.</param>
    /// <returns>The kind.</returns>
    private static GlyphPointKind KindOf(TextServer.ContourPointTag tag) => tag switch
    {
        TextServer.ContourPointTag.OffConic => GlyphPointKind.Conic,
        TextServer.ContourPointTag.OffCubic => GlyphPointKind.Cubic,
        _ => GlyphPointKind.OnCurve,
    };
}
