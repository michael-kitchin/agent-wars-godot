using System.Collections.Immutable;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Panels;

/// <summary>The crosshatch of the legend's rubble chip, clipped to the chip.</summary>
/// <remarks>
/// <para>Purpose: The hatch lines run at 45 degrees both ways, a fixed step apart, and stop at the chip's edge instead of drawing past it.</para>
/// <para>When to use: When the legend draws its rubble chip.</para>
/// <para>Expected outcome: Line segments inside the box from (0, 0) to (width, height).</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LegendHatch
{
    /// <summary>Gives the hatch lines of a chip.</summary>
    /// <remarks>
    /// <para>Purpose: Each line starts on the chip's top or bottom edge at a multiple of the step left of the chip, as the unclipped hatch did, and is cut where it leaves the chip, so its spacing and angle stay the same.</para>
    /// <para>When to use: With the chip's size in pixels.</para>
    /// <para>Expected outcome: For each offset, a falling and a rising line, both within the box. A line that only touches a corner is left out.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a step that is not above 0.</para>
    /// </remarks>
    /// <param name="width">The chip's width.</param>
    /// <param name="height">The chip's height.</param>
    /// <param name="step">The space between two lines along the chip's edge.</param>
    /// <returns>The segments.</returns>
    public static ImmutableArray<PlaneSegment> Lines(double width, double height, double step)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step);
        ImmutableArray<PlaneSegment>.Builder lines = ImmutableArray.CreateBuilder<PlaneSegment>();
        for (double offset = -height; offset < width; offset += step)
        {
            // Both lines of an offset run x = offset + t for t from 0 to the height, so one cut fits both.
            double first = Math.Max(0.0, -offset);
            double last = Math.Min(height, width - offset);
            if (last - first <= 1e-9)
            {
                continue;
            }

            lines.Add(new PlaneSegment(new PlanePoint(offset + first, height - first), new PlanePoint(offset + last, height - last)));
            lines.Add(new PlaneSegment(new PlanePoint(offset + first, first), new PlanePoint(offset + last, last)));
        }

        return lines.ToImmutable();
    }
}
