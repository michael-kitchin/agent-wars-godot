using System.Collections.Immutable;

namespace AgentWars.Presentation.Splash;

/// <summary>What a point of a font's outline stands for.</summary>
/// <remarks>
/// <para>Purpose: Says how a point shapes the curve, without the engine's own tags.</para>
/// <para>When to use: On each point of a <see cref="GlyphContour"/>.</para>
/// <para>Expected outcome: One of three kinds.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GlyphPointKind
{
    /// <summary>A point that the outline passes through.</summary>
    OnCurve,

    /// <summary>The control point of a quadratic (conic) curve.</summary>
    Conic,

    /// <summary>One of the two control points of a cubic curve.</summary>
    Cubic,
}

/// <summary>One closed contour of a glyph's outline, with +Y up.</summary>
/// <remarks>
/// <para>Purpose: The font's outline as plain values, so the flattening is tested.</para>
/// <para>When to use: Made by the engine side from the font and read by <see cref="GlyphFlattening"/>.</para>
/// <para>Expected outcome: An immutable value whose last point is followed by its first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Points">The points in order around the contour, the first not repeated.</param>
public sealed record GlyphContour(ImmutableArray<(double X, double Y, GlyphPointKind Kind)> Points);
