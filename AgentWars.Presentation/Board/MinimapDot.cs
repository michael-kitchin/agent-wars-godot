using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Board;

/// <summary>A dot for one visible stack on the minimap.</summary>
/// <remarks>
/// <para>Purpose: Shows where the stacks that the seat sees are.</para>
/// <para>When to use: Returned by <see cref="MinimapPainter.Dots"/>.</para>
/// <para>Expected outcome: An immutable value in picture pixels.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="X">The pixel column, which may be a fraction.</param>
/// <param name="Y">The pixel row, which may be a fraction.</param>
/// <param name="Color">The owner's map color, or gray for a mixed stack.</param>
public readonly record struct MinimapDot(double X, double Y, RgbColor Color);
