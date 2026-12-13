namespace AgentWars.Presentation.Board;

/// <summary>Where one glyph stands in a hex, and how big it is.</summary>
/// <remarks>
/// <para>Purpose: Ports the sizes and offsets of the reference's <c>drawTerrainInfrastructureGlyphs</c>, in units of the hex's span.</para>
/// <para>When to use: Returned by <see cref="InfraGlyphs"/>.</para>
/// <para>Expected outcome: An immutable value. The offsets are from the hex's center.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">An airplane or an anchor.</param>
/// <param name="Right">How far to the right of the center, in world units.</param>
/// <param name="Up">How far above the center on the screen (toward the north of the map), in world units.</param>
/// <param name="Size">The side of the glyph's square, in world units.</param>
public readonly record struct GlyphPlace(InfraKind Kind, double Right, double Up, double Size);
