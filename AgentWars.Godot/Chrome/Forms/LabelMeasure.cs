using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>Measures labels with the theme's font, for the layout model.</summary>
/// <remarks>
/// <para>Purpose: Answers <see cref="ILabelMeasure"/> from real fonts: how many lines a label takes at a width, and how tall one line is.</para>
/// <para>When to use: <see cref="FormColumns"/> builds one for each layout pass. Its static members also measure a note row's text.</para>
/// <para>Expected outcome: The same line breaks as a <see cref="Label"/> with word-smart wrapping. It measures right only for a label that is inside the tree, under the chrome's theme.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LabelMeasure : ILabelMeasure
{
    private readonly IReadOnlyList<Label?> _labels;

    /// <summary>Makes a measure for the labels of one pass, indexed by row.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the labels, so the model can ask by row index.</para>
    /// <para>When to use: Once for each layout pass.</para>
    /// <para>Expected outcome: A null entry stands for a self-labelled row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="labels">The label of each row, or null.</param>
    public LabelMeasure(IReadOnlyList<Label?> labels)
    {
        _labels = labels;
    }

    /// <summary>How many lines a label's text takes at a width.</summary>
    /// <remarks>
    /// <para>Purpose: Counts lines with one text paragraph that breaks as a word-smart label does.</para>
    /// <para>When to use: By the model, and for note rows.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="width">The width it may use.</param>
    public static int LinesOf(Label label, float width)
    {
        if (string.IsNullOrEmpty(label.Text) || width <= 0f)
        {
            return 1;
        }

        using var paragraph = new TextParagraph();
        paragraph.AddString(label.Text, label.GetThemeFont("font"), label.GetThemeFontSize("font_size"));
        paragraph.Width = width;
        paragraph.BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound
            | TextServer.LineBreakFlag.Adaptive | label.AutowrapTrimFlags;
        return Math.Max(1, paragraph.GetLineCount());
    }

    /// <summary>The height of one line of a label, line spacing included.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the layout centre a one-line label and size a wrapped one.</para>
    /// <para>When to use: By the model, and for note rows.</para>
    /// <para>Expected outcome: The font's height plus the label's line spacing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    public static float LineHeightOf(Label label) =>
        label.GetThemeFont("font").GetHeight(label.GetThemeFontSize("font_size")) + label.GetThemeConstant("line_spacing");

    /// <summary>The width of a label's text on one line.</summary>
    /// <remarks>
    /// <para>Purpose: A label's natural width, with one pixel of slack against rounding.</para>
    /// <para>When to use: When a pair is measured.</para>
    /// <para>Expected outcome: 0 for an empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    public static float NaturalWidth(Label label) =>
        string.IsNullOrEmpty(label.Text)
            ? 0f
            : label.GetThemeFont("font").GetMultilineStringSize(label.Text, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X + 1f;

    /// <inheritdoc />
    public int LinesAt(int row, float width) => _labels[row] is { } label ? LinesOf(label, width) : 0;

    /// <inheritdoc />
    public float LineHeight(int row) => _labels[row] is { } label ? LineHeightOf(label) : 1f;
}
