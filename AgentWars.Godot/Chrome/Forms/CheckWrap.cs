using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>Wraps a check box's long label to its column.</summary>
/// <remarks>
/// <para>Purpose: A long label makes a check box taller and not wider, so that the form is no wider than its lists need.</para>
/// <para>When to use: By <see cref="FormColumns"/> on each layout pass, when its checks wrap.</para>
/// <para>Expected outcome: The entry holds the broken text, its width and the height that the break adds. The box itself changes only when the form sorts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CheckWrap
{
    /// <summary>Measures a check box at its column's width.</summary>
    /// <remarks>
    /// <para>Purpose: The width and the height must be right in the same measure, so both come from the broken text before the box shows it.</para>
    /// <para>When to use: After the form's pair columns are solved.</para>
    /// <para>Expected outcome: <see cref="FormPair.Wrapped"/>, <see cref="FormPair.WrappedWidth"/>, <see cref="FormPair.ExtraHeight"/> and <see cref="FormPair.BoxOffset"/> are set. An entry with no kept text is left alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The entry of a check box.</param>
    /// <param name="boundary">Where the second column of boxes should start.</param>
    /// <param name="pairsWidth">The width of the form's pair columns.</param>
    public static void Measure(FormPair item, float boundary, float pairsWidth)
    {
        if (item.FullText is not { } full || item.Control is not CheckBox box)
        {
            return;
        }

        Font font = box.GetThemeFont("font");
        int size = box.GetThemeFontSize("font_size");
        float LineWidth(string line) => font.GetStringSize(line, HorizontalAlignment.Left, -1f, size).X;
        float Widest(string text) => text.Split('\n').Max(LineWidth);
        float Height(string text) => font.GetMultilineStringSize(text, HorizontalAlignment.Left, -1f, size).Y;

        // The overhead, the box and its gap, is the same whatever text the box shows now.
        float overhead = box.GetCombinedMinimumSize().X - Widest(box.Text);
        (float first, float second) = FormCheckColumns.WrapWidths(boundary, pairsWidth, overhead);
        item.Wrapped = TextLines.Break(full, item.Slot == 0 ? first : second, LineWidth);
        item.WrappedWidth = overhead + Widest(item.Wrapped);
        item.ExtraHeight = Height(item.Wrapped) - Height(box.Text);
        item.BoxOffset = FormCheckColumns.BoxOffset(Height(item.Wrapped), Height(full));
    }
}
