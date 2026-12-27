using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The layout of airport and seaport glyphs.</summary>
/// <remarks>
/// <para>Purpose: Ports the constants of <c>terrainInfrastructureOverlay.ts</c> at the reference tag: the glyph's side is 22 percent of the hex's span in the reference and 16.5 percent here, at the owner's request, an anchor is 3 percent larger than an airplane, a lone glyph is scaled up by the square root of 1.2, a pair sits a tenth of the span apart on the diagonal, and in the normal view the center is 14 percent of the span above the hex's center.</para>
/// <para>When to use: By the glyph layer, with the span of the hex or cell in world units.</para>
/// <para>Expected outcome: Places that the layer turns into billboards.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class InfraGlyphs
{
    /// <summary>The glyph's side as a part of the span: the reference's 0.22, a quarter smaller at the owner's request (December 24, 2026).</summary>
    public const double AirFactor = 0.22 * 0.75;

    /// <summary>How much larger the anchor is than the airplane.</summary>
    public const double AnchorRatio = 1.03;

    /// <summary>How far above the center the normal view puts the glyphs, as a part of the span.</summary>
    public const double StrategicLift = 0.14;

    /// <summary>The area scale of a glyph on a cell of the close view, and of a lone glyph.</summary>
    public const double AreaScale = 1.2;

    /// <summary>The offset of a pair, as a part of the span.</summary>
    public const double PairOffset = 0.1;

    /// <summary>The airplane's width as a part of its square.</summary>
    public const double AirplaneWidth = 0.74;

    /// <summary>The airplane's height as a part of its square.</summary>
    public const double AirplaneHeight = 1.0 - ((1.0 - AirplaneWidth) / 2.0);

    /// <summary>Lays out the glyphs of one hex or cell.</summary>
    /// <remarks>
    /// <para>Purpose: One glyph is centered, and two sit on a diagonal with the airplane to the upper left.</para>
    /// <para>When to use: When a layer builds the glyphs of a hex (normal view) or a cell (close view).</para>
    /// <para>Expected outcome: Nothing when neither flag is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The width of the hex or cell across its flats, in world units.</param>
    /// <param name="airport">Whether to draw an airplane.</param>
    /// <param name="seaport">Whether to draw an anchor.</param>
    /// <param name="close">Whether this is a cell of the close view, which is larger and has no lift.</param>
    public static ImmutableArray<GlyphPlace> Layout(double span, bool airport, bool seaport, bool close)
    {
        if (!airport && !seaport)
        {
            return [];
        }

        double lin = close ? Math.Sqrt(AreaScale) : 1.0;
        double air = span * AirFactor * lin;
        double anchor = air * AnchorRatio;
        double lift = close ? 0.0 : span * StrategicLift;
        if (airport && seaport)
        {
            double off = span * PairOffset * lin;
            return [new GlyphPlace(InfraKind.Airport, -off, lift + off, air), new GlyphPlace(InfraKind.Seaport, off, lift - off, anchor)];
        }

        double solo = Math.Sqrt(AreaScale);
        return airport ? [new GlyphPlace(InfraKind.Airport, 0.0, lift, air * solo)] : [new GlyphPlace(InfraKind.Seaport, 0.0, lift, anchor * solo)];
    }

    /// <summary>Lays out the glyphs of a hex that may also hold a build panel.</summary>
    /// <remarks>
    /// <para>Purpose: A panel stands on the camera's side of the hex, so the glyphs of its hex move to the far side, whichever way the camera looks.</para>
    /// <para>When to use: In place of <see cref="Layout(double, bool, bool, bool)"/> wherever panels show.</para>
    /// <para>Expected outcome: Without a panel, the usual layout. With one, offsets on the map whose far-side part is at least the usual lift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="span">The hex's span in world units.</param>
    /// <param name="airport">Whether the hex has an airport.</param>
    /// <param name="seaport">Whether the hex has a seaport.</param>
    /// <param name="close">Whether the close view is on.</param>
    /// <param name="cameraYawDegrees">The camera's turn.</param>
    /// <param name="panelShown">Whether the hex shows a build panel.</param>
    public static ImmutableArray<GlyphPlace> Layout(double span, bool airport, bool seaport, bool close, double cameraYawDegrees, bool panelShown)
    {
        ImmutableArray<GlyphPlace> places = Layout(span, airport, seaport, close);
        if (!panelShown || places.IsEmpty)
        {
            return places;
        }

        // The close view centers its glyphs, so they get the strategic view's lift before they are turned away from the panel.
        double lift = close ? span * StrategicLift : 0.0;
        return
        [
            .. places.Select(place =>
            {
                (double x, double z) = CameraPose.Rotate(place.Right, -(place.Up + lift), cameraYawDegrees);
                return place with { Right = x, Up = -z };
            }),
        ];
    }
}
