namespace AgentWars.Presentation.Forms;

/// <summary>What the layout asks about a label's text.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="FormColumnLayout"/> count wrapped lines without a font.</para>
/// <para>When to use: The client implements it with the theme's font. A test implements it with arithmetic.</para>
/// <para>Expected outcome: Both answers depend only on the row and the width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface ILabelMeasure
{
    /// <summary>How many lines the row's label takes at a width.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the layout whether a label is taller than its control.</para>
    /// <para>When to use: While balancing label and control widths, and when placing a row.</para>
    /// <para>Expected outcome: At least 1, or 0 for a self-labelled row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index in the input list.</param>
    /// <param name="width">The width the label may use.</param>
    int LinesAt(int row, float width);

    /// <summary>The height of one line of the row's label, line spacing included.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the layout centre a one-line label on its control and size a wrapped one.</para>
    /// <para>When to use: When a row is placed.</para>
    /// <para>Expected outcome: A positive height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row's index in the input list.</param>
    float LineHeight(int row);
}
