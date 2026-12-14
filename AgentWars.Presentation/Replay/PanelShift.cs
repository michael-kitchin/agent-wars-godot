namespace AgentWars.Presentation.Replay;

/// <summary>Keeps a moved panel inside the map's area.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>clampPanelShift</c>. The panel moves by a shift from its home place, and the shift is clamped so that the panel stays inside the area. A panel larger than the area keeps its near edge on the area.</para>
/// <para>When to use: When the grip moves the panel, and after a resize or when the console or the slider's row changes the area.</para>
/// <para>Expected outcome: A shift. These are display math, so they never log.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PanelShift
{
    /// <summary>Clamps a shift along one axis.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the box inside the area.</para>
    /// <para>When to use: Once for each axis.</para>
    /// <para>Expected outcome: The wanted shift, or the nearest shift that keeps the box inside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="wanted">The shift that the pointer asks for.</param>
    /// <param name="homeStart">Where the box starts with no shift.</param>
    /// <param name="size">How long the box is.</param>
    /// <param name="areaStart">Where the area starts.</param>
    /// <param name="areaEnd">Where the area ends.</param>
    public static double Clamp(double wanted, double homeStart, double size, double areaStart, double areaEnd)
    {
        double lowest = areaStart - homeStart;
        double highest = Math.Max(lowest, areaEnd - homeStart - size);
        return Math.Min(Math.Max(wanted, lowest), highest);
    }
}
