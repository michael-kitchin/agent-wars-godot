namespace AgentWars.Presentation.Forms;

/// <summary>The shape that the forms of match options share.</summary>
/// <remarks>
/// <para>Purpose: Game Options on the new-game screen and the Match tab of Settings show the same options, so their rows and sections have one shape.</para>
/// <para>When to use: By both forms.</para>
/// <para>Expected outcome: A section is a divider, a gap, its title and its rows, with <see cref="RowGap"/> between all of them and nothing that closes it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OptionFormLook
{
    /// <summary>The gap between the rows of the form.</summary>
    public const float RowGap = 6f;

    /// <summary>The height of the line that opens a section.</summary>
    public const float DividerHeight = 1f;

    /// <summary>The extra room between a section's line and its title.</summary>
    public const float GapUnderDivider = 4f;

    /// <summary>The size of a section's title.</summary>
    public const int TitleFontSize = 11;

    /// <summary>The room between the last section and the buttons under a form that has them.</summary>
    public const float GapAboveFooter = 4f;
}
