namespace AgentWars.Presentation.Map;

/// <summary>How one kind of line is drawn.</summary>
/// <remarks>
/// <para>Purpose: A line has a narrow core of one color over a wider outline of another, so it reads on any ground. Widths and dash lengths are in screen pixels at every zoom. A dash cuts only the core, and the outline is always solid.</para>
/// <para>When to use: Read from <see cref="GroundLineStyles"/> by whatever draws a line.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record GroundLineStyle
{
    /// <summary>The color of the core.</summary>
    public required RgbColor Core { get; init; }

    /// <summary>The opacity of the core, from 0 to 1.</summary>
    public required double CoreOpacity { get; init; }

    /// <summary>The width of the core in pixels.</summary>
    public required double CoreWidth { get; init; }

    /// <summary>The color of the outline.</summary>
    public required RgbColor Outline { get; init; }

    /// <summary>The opacity of the outline, from 0 to 1.</summary>
    public required double OutlineOpacity { get; init; }

    /// <summary>The width of the whole line, outline included, in pixels.</summary>
    public required double FullWidth { get; init; }

    /// <summary>The length of a dash of the core in pixels, or 0 for a solid line.</summary>
    public double DashOn { get; init; }

    /// <summary>The length of the gap between dashes in pixels, or 0 for a solid line.</summary>
    public double DashOff { get; init; }

    /// <summary>Tells whether the core is dashed.</summary>
    public bool IsDashed => DashOn > 0.0;
}
