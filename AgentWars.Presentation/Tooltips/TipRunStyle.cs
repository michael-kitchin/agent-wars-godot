namespace AgentWars.Presentation.Tooltips;

/// <summary>How a run of tip text is drawn.</summary>
/// <remarks>
/// <para>Purpose: Names the three looks of a tip's text.</para>
/// <para>When to use: In a <see cref="TipRun"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum TipRunStyle
{
    /// <summary>Plain text.</summary>
    /// <remarks>
    /// <para>Purpose: The default.</para>
    /// <para>When to use: Most text.</para>
    /// <para>Expected outcome: The tip's own color and weight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Plain,

    /// <summary>Bold text.</summary>
    /// <remarks>
    /// <para>Purpose: Names and totals.</para>
    /// <para>When to use: Where Electron uses strong text.</para>
    /// <para>Expected outcome: Heavier type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Bold,

    /// <summary>Muted text.</summary>
    /// <remarks>
    /// <para>Purpose: Secondary facts.</para>
    /// <para>When to use: Where Electron dims text.</para>
    /// <para>Expected outcome: The muted color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Muted,

    /// <summary>A half-line gap.</summary>
    /// <remarks>
    /// <para>Purpose: Electron's tooltips separate their sections with a line break and a half-em spacer.</para>
    /// <para>When to use: As the only run of a line between two sections. Its text is empty.</para>
    /// <para>Expected outcome: The line is drawn half as tall as a text line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SectionGap,
}
