using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A dialog's centered text, as wide as it needs to be.</summary>
/// <remarks>
/// <para>Purpose: A sentence that fits on one line stays on one line, as in the reference, and only a text wider than <see cref="ChromeMetrics.DialogTextMost"/>, or than the dialog's area, wraps.</para>
/// <para>When to use: Made by <c>ModalDialog.Copy</c> for the text of a dialog.</para>
/// <para>Expected outcome: The label's least width follows <see cref="ChromeMetrics.DialogTextWidth"/> while it shows, and is measured again only when the text or the area changes.</para>
/// <para>Exceptions: A text with line breaks takes the width of its widest line.</para>
/// </remarks>
internal sealed partial class DialogCopy : Label
{
    /// <summary>The text that was measured last.</summary>
    private string _measured = string.Empty;

    /// <summary>The area width that was used last.</summary>
    private float _area = -1f;

    /// <summary>Sets the least width when the text or the area changed.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the width in step with a text that changes and a window that is resized.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: Nothing while the label is hidden or nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || FindDialog() is not { } dialog)
        {
            return;
        }

        float area = dialog.AreaWidth();
        if (string.Equals(Text, _measured, StringComparison.Ordinal) && Math.Abs(area - _area) < 0.5f)
        {
            return;
        }

        _measured = Text;
        _area = area;
        Font font = GetThemeFont("font");
        int size = GetThemeFontSize("font_size");
        double widest = 0;
        foreach (string line in Text.Split('\n'))
        {
            widest = Math.Max(widest, font.GetStringSize(line, HorizontalAlignment.Left, -1f, size).X);
        }

        CustomMinimumSize = new Vector2((float)ChromeMetrics.DialogTextWidth(widest, area), 0f);
    }

    /// <summary>Finds the dialog that holds this text.</summary>
    private ModalDialog? FindDialog()
    {
        for (Node? node = GetParent(); node is not null; node = node.GetParent())
        {
            if (node is ModalDialog dialog)
            {
                return dialog;
            }
        }

        return null;
    }
}
