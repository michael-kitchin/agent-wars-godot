using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>Measures the natural width of a form's controls.</summary>
/// <remarks>
/// <para>Purpose: Gives a list the width of its widest item, a value the width of its text, and a text field the width of what it typically holds.</para>
/// <para>When to use: <see cref="FormColumns"/> calls <see cref="Natural"/> on each pass. A screen calls <see cref="Fit"/> once for each text field.</para>
/// <para>Expected outcome: Widths in the control's own font, which is the chrome's only for a control inside the tree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FieldWidths
{
    private const float CaretSlack = 8f;

    /// <summary>The natural width of a control.</summary>
    /// <remarks>
    /// <para>Purpose: A clipped list or button has a minimum width with no text in it, so the text is added here.</para>
    /// <para>When to use: By the container, for each pair.</para>
    /// <para>Expected outcome: A list or a clipped button: its own minimum plus its widest text. A value: its text. Anything else: its combined minimum width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    /// <param name="kind">What the control is.</param>
    public static float Natural(Control control, FieldKind kind)
    {
        switch (control)
        {
            case OptionButton list when kind == FieldKind.List:
                float widest = 0f;
                for (int i = 0; i < list.ItemCount; i++)
                {
                    widest = Math.Max(widest, TextWidth(list, list.GetItemText(i)));
                }

                return Math.Max(list.CustomMinimumSize.X, list.GetMinimumSize().X + widest + 1f);
            case Button { ClipText: true } button:
                return Math.Max(button.CustomMinimumSize.X, button.GetMinimumSize().X + TextWidth(button, button.Text) + 1f);
            case Label label when kind == FieldKind.Value:
                return Math.Max(label.CustomMinimumSize.X, LabelMeasure.NaturalWidth(label));
            default:
                return control.GetCombinedMinimumSize().X;
        }
    }

    /// <summary>Sets a text field's width from what it typically holds.</summary>
    /// <remarks>
    /// <para>Purpose: A field's width comes from a typical value, not from its maximum length.</para>
    /// <para>When to use: Once for each text field, after it is in the tree.</para>
    /// <para>Expected outcome: The field's minimum width is the typical text's width, its style margins and room for the caret. Its height is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The field.</param>
    /// <param name="typical">The text the field typically holds. For a secret, the secret character repeated.</param>
    public static void Fit(LineEdit edit, string typical)
    {
        float margins = edit.GetThemeStylebox("normal").GetMinimumSize().X;
        edit.CustomMinimumSize = new Vector2(TextWidth(edit, typical) + margins + CaretSlack, edit.CustomMinimumSize.Y);
    }

    /// <summary>Sets a list's width from a typical item, so that a long list of items does not decide it.</summary>
    /// <remarks>
    /// <para>Purpose: The model list holds hundreds of long labels that arrive after the popover opens, and they must not size it.</para>
    /// <para>When to use: Once, after the list is in the tree.</para>
    /// <para>Expected outcome: The list's minimum width is its own minimum plus the typical text's width. Longer items clip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="list">The list.</param>
    /// <param name="typical">A typical item's text.</param>
    public static void FitList(OptionButton list, string typical) =>
        list.CustomMinimumSize = new Vector2(list.GetMinimumSize().X + TextWidth(list, typical) + 1f, list.CustomMinimumSize.Y);

    private static float TextWidth(Control control, string text) =>
        text.Length == 0
            ? 0f
            : control.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, control.GetThemeFontSize("font_size")).X;
}
