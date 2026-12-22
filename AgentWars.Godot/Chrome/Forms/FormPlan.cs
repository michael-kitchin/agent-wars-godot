using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>The solved rows of a <see cref="FormColumns"/> and their heights.</summary>
/// <remarks>
/// <para>Purpose: Pairs the model's answer with the rows it was asked about, and works out each row's height.</para>
/// <para>When to use: <see cref="FormColumns"/> makes one for each pass.</para>
/// <para>Expected outcome: One height for each line, and the total height with the gaps.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class FormPlan
{
    private readonly float _rowMinHeight;

    /// <summary>Works out the heights of every line.</summary>
    /// <remarks>
    /// <para>Purpose: A pair line is as tall as its tallest pair, a note as tall as its wrapped lines.</para>
    /// <para>When to use: Once for each pass.</para>
    /// <para>Expected outcome: <see cref="Heights"/> and <see cref="Height"/> are set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The visible entries, line by line.</param>
    /// <param name="layout">The model's answer.</param>
    /// <param name="rowGap">The gap between lines.</param>
    /// <param name="rowMinHeight">The least height of a line of pairs.</param>
    public FormPlan(List<List<FormPair>> lines, FormLayout layout, float rowGap, float rowMinHeight)
    {
        Lines = lines;
        Layout = layout;
        _rowMinHeight = rowMinHeight;
        Heights = lines.Select(LineHeight).ToList();
        Height = Heights.Count == 0 ? 0f : Heights.Sum() + rowGap * (Heights.Count - 1);
    }

    /// <summary>The visible entries, line by line.</summary>
    public List<List<FormPair>> Lines { get; }

    /// <summary>The model's answer.</summary>
    public FormLayout Layout { get; }

    /// <summary>The height of each line.</summary>
    public List<float> Heights { get; }

    /// <summary>The total height, gaps included.</summary>
    public float Height { get; }

    /// <summary>The form's width.</summary>
    public float Width => Layout.Width;

    /// <summary>The height of a note at the width it gets.</summary>
    /// <remarks>
    /// <para>Purpose: A note wraps from the control column to the form's right edge.</para>
    /// <para>When to use: When a note is measured and placed.</para>
    /// <para>Expected outcome: Its lines times the line height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="note">The note entry.</param>
    public float NoteHeight(FormPair note)
    {
        var label = (Label)note.Control!;
        float width = Math.Max(1f, Layout.Width - Layout.Pairs[0].ControlX);
        return LabelMeasure.LinesOf(label, width) * LabelMeasure.LineHeightOf(label);
    }

    private float LineHeight(List<FormPair> line)
    {
        float height = 0f;
        foreach (FormPair item in line)
        {
            float own = item.Control!.GetCombinedMinimumSize().Y;
            height = Math.Max(height, item.Role switch
            {
                FormRole.Pair => Math.Max(Layout.Rows[item.Row].Height, own),
                FormRole.Note => NoteHeight(item),
                _ => own,
            });
        }

        return line[0].Role == FormRole.Pair ? Math.Max(height, _rowMinHeight) : height;
    }
}
