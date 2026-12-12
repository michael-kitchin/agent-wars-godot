namespace AgentWars.Presentation.Map;

/// <summary>The bounding box of a set of hexes, in the frame of one reference longitude.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>MapExtentBox</c>. A camera fits itself to this box.</para>
/// <para>When to use: Read it from <see cref="MapExtent.BoxForHexes"/>.</para>
/// <para>Expected outcome: South is not above North, and the latitudes stay inside the Web Mercator limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="South">The southern edge, in degrees.</param>
/// <param name="West">The western edge, in degrees.</param>
/// <param name="North">The northern edge, in degrees.</param>
/// <param name="East">The eastern edge, in degrees, which may exceed 180.</param>
/// <param name="ReferenceLongitude">The reference longitude the box is drawn around.</param>
public readonly record struct MapExtentBox(double South, double West, double North, double East, double ReferenceLongitude);
