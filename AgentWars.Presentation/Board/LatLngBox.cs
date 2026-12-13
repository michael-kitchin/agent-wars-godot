namespace AgentWars.Presentation.Board;

/// <summary>A box of latitudes and longitudes, in degrees.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>LatLngFrameBox</c>, the shape that camera framing works in.</para>
/// <para>When to use: By <see cref="MapFraming"/>.</para>
/// <para>Expected outcome: An immutable box. Longitudes are aligned to one reference, so a box over 180 degrees has a west above its east only when callers aligned wrongly.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="South">The southern latitude.</param>
/// <param name="West">The western longitude.</param>
/// <param name="North">The northern latitude.</param>
/// <param name="East">The eastern longitude.</param>
public readonly record struct LatLngBox(double South, double West, double North, double East);
