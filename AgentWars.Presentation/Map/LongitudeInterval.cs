namespace AgentWars.Presentation.Map;

/// <summary>The shortest span of longitudes that holds a set of points, possibly across 180 degrees.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>LongitudeInterval</c>. East may exceed 180, and west may be below -180, so a span that crosses the antimeridian stays one short run of numbers.</para>
/// <para>When to use: Read it from <see cref="MapExtent.IntervalFromCenters"/>.</para>
/// <para>Expected outcome: West is never greater than East.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="West">The western edge, in degrees.</param>
/// <param name="East">The eastern edge, in degrees, which may exceed 180.</param>
/// <param name="ReferenceLongitude">The middle of the span, which is the reference longitude to draw around.</param>
/// <param name="CrossesAntimeridian">Whether the span passes 180 degrees.</param>
public readonly record struct LongitudeInterval(double West, double East, double ReferenceLongitude, bool CrossesAntimeridian);
