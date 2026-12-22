using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The small controls that the commander popover builds its fields from.</summary>
/// <remarks>
/// <para>Purpose: Keeps the popover's look in one place: notes, labels, text fields and labeled lines.</para>
/// <para>When to use: When the commander popover builds its fields.</para>
/// <para>Expected outcome: Each method returns a new control with the popover's style.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CommanderPopoverParts
{
    /// <summary>The width of the right-aligned field labels, so the fields line up.</summary>
    private const float LabelWidth = 70f;

    /// <summary>Makes a wrapped note label, hidden until it has text.</summary>
    /// <remarks>
    /// <para>Purpose: The key note, the model status and the doctrine description share one look.</para>
    /// <para>When to use: When the note fields are made.</para>
    /// <para>Expected outcome: A hidden 12 px label in the muted or error color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static Label Note(bool error)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false, CustomMinimumSize = new Vector2(120f, 0f) };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(error ? ChromeColors.ErrorText : ChromeColors.MutedText));
        return label;
    }

    /// <summary>Stacks a field over its note.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the note under its own field in the grid's second column.</para>
    /// <para>When to use: For the key field and the model line.</para>
    /// <para>Expected outcome: A filling column with the field and the note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static VBoxContainer WithNote(Control field, Label note)
    {
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 4);
        cell.AddChild(field);
        cell.AddChild(note);
        return cell;
    }

    /// <summary>Makes a right-aligned field label of the shared width.</summary>
    /// <remarks>
    /// <para>Purpose: Lines the fields up behind their labels as the reference does.</para>
    /// <para>When to use: For every labeled field.</para>
    /// <para>Expected outcome: A 30 px tall label aligned to the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static Label FieldLabel(string text) => new() { Text = text, CustomMinimumSize = new Vector2(LabelWidth, 30f), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };

    /// <summary>Makes a text field in the console's field style.</summary>
    /// <remarks>
    /// <para>Purpose: The nickname and key fields share one look.</para>
    /// <para>When to use: When the fields are built.</para>
    /// <para>Expected outcome: A named, filling text field with its frame and colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static LineEdit Field(string name)
    {
        var edit = new LineEdit { Name = name, CustomMinimumSize = new Vector2(0f, 30f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(ChromeColors.FieldBorder), ContentMarginLeft = 8f, ContentMarginRight = 8f };
        box.SetBorderWidthAll(1);
        edit.AddThemeStyleboxOverride("normal", box);
        edit.AddThemeStyleboxOverride("focus", box);
        edit.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        edit.AddThemeColorOverride("caret_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        return edit;
    }

    /// <summary>Puts a label before a field.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the layout of the labeled lists.</para>
    /// <para>When to use: For the reasoning, provider and doctrine lists.</para>
    /// <para>Expected outcome: A filling line with the label and the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal static HBoxContainer Pair(string label, Control field)
    {
        var pair = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkBegin };
        pair.AddThemeConstantOverride("separation", 8);
        pair.AddChild(FieldLabel(label));
        pair.AddChild(field);
        return pair;
    }
}
