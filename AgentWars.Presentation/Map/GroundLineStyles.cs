namespace AgentWars.Presentation.Map;

/// <summary>The style of each kind of ground line.</summary>
/// <remarks>
/// <para>Purpose: One table holds the look of every line, so the colors and widths are tested together. Two rules hold for them: each kind reads against every ground color, and no two kinds can be taken for each other. The tests of this table check both.</para>
/// <para>When to use: When a line is drawn, or when a test judges how lines read.</para>
/// <para>Expected outcome: A style for every kind. A disputed state border has the style of a state border.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GroundLineStyles
{
    /// <summary>Gives the style of a kind of line.</summary>
    /// <remarks>
    /// <para>Purpose: The lookup.</para>
    /// <para>When to use: When a line is drawn.</para>
    /// <para>Expected outcome: The kind's style.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="kind">The kind of line.</param>
    public static GroundLineStyle Of(GroundLineKind kind) => Of(MapPaletteChoice.Process.Palette, kind);

    /// <summary>Gives the style of a kind of line in a given palette.</summary>
    /// <remarks>
    /// <para>Purpose: The form that tests use, so a palette can be checked without choosing it for the program.</para>
    /// <para>When to use: By tests, and by <see cref="Of(GroundLineKind)"/> with the palette in force.</para>
    /// <para>Expected outcome: The kind's style in that palette.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</para>
    /// </remarks>
    /// <param name="palette">The palette.</param>
    /// <param name="kind">The kind of line.</param>
    public static GroundLineStyle Of(MapPalette palette, GroundLineKind kind)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.LineOf(kind);
    }
}
