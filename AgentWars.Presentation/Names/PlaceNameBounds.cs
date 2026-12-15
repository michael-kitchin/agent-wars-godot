namespace AgentWars.Presentation.Names;

/// <summary>The box in degrees around all anchors of a feature.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelBounds</c>. A name is looked at only when its box meets the view.</para>
/// <para>When to use: Read from <see cref="PlaceNameFeature"/>.</para>
/// <para>Expected outcome: The smallest box that holds the anchor points. It does not wrap at the antimeridian.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="West">The smallest longitude.</param>
/// <param name="South">The smallest latitude.</param>
/// <param name="East">The largest longitude.</param>
/// <param name="North">The largest latitude.</param>
public readonly record struct PlaceNameBounds(double West, double South, double East, double North);
