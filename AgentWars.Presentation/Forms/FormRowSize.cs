namespace AgentWars.Presentation.Forms;

/// <summary>One label and control pair, as the client measured it.</summary>
/// <remarks>
/// <para>Purpose: Carries the natural sizes that <see cref="FormColumnLayout"/> needs, so that the model never touches a font or a node.</para>
/// <para>When to use: The client builds one for every visible pair, in row order, and puts them in a <see cref="FormInput"/>.</para>
/// <para>Expected outcome: An immutable value. A row's position in the input list is its row index.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Pair">Which pair column of its row the pair sits in: 0, or 1 in a form with two pairs per row.</param>
/// <param name="Kind">What the control is.</param>
/// <param name="LabelWidth">The label's natural width on one line, or 0 for a self-labelled check.</param>
/// <param name="ControlWidth">The control's natural width.</param>
/// <param name="ControlHeight">The control's height, or the height of the part of a composite cell that the label lines up with.</param>
public sealed record FormRowSize(int Pair, FieldKind Kind, float LabelWidth, float ControlWidth, float ControlHeight)
{
    /// <summary>The width of the narrow column before the label, or 0 when the row has none.</summary>
    public float LeadWidth { get; init; }

    /// <summary>The width of the narrow column after the label, or 0 when the row has none.</summary>
    public float TagWidth { get; init; }

    /// <summary>Whether this is a check box with its own text: its label width is 0, its pair is 0, and the row holds nothing else.</summary>
    public bool IsSelfLabelled { get; init; }
}
