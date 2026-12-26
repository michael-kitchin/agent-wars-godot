using System.Collections.Immutable;
using AgentWars.Presentation.Messages;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A row of marks before a text, centred on the text's first line.</summary>
/// <remarks>
/// <para>Purpose: The arrow, the flag and the words of a message line share one middle, by <see cref="InlineMarks"/>.</para>
/// <para>When to use: For a line of the message window or of a message in the Reports tab.</para>
/// <para>Expected outcome: The items are placed when the row enters the tree, where the fonts are known. The text takes the row's width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MarkRow : HBoxContainer
{
    private readonly Control[] _marks;
    private readonly Control _text;
    private readonly bool _italic;

    /// <summary>Makes a row.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the row shows until it enters the tree.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: An empty row with its items waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="marks">The marks, in order.</param>
    /// <param name="text">The words.</param>
    /// <param name="italic">Whether rich words are drawn in italics.</param>
    public MarkRow(Control[] marks, Control text, bool italic = false)
    {
        _marks = marks;
        _text = text;
        _italic = italic;
        AddThemeConstantOverride("separation", 4);
    }

    /// <summary>Places the items.</summary>
    /// <remarks>
    /// <para>Purpose: Measures the items with their fonts in force.</para>
    /// <para>When to use: Called by Godot when the row enters the tree.</para>
    /// <para>Expected outcome: Each item in a margin that moves it down to the shared middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Control[] items = [.. _marks, _text];
        foreach (Control item in items)
        {
            item.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var holder = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = item == _text ? SizeFlags.ExpandFill : SizeFlags.Fill };
            holder.AddChild(item);
            AddChild(holder);
        }

        ImmutableArray<float> offsets = InlineMarks.TopOffsets([.. _marks.Select(mark => mark.GetCombinedMinimumSize().Y), FirstLine()]);
        for (int index = 0; index < items.Length; index++)
        {
            ((MarginContainer)items[index].GetParent()).AddThemeConstantOverride("margin_top", (int)offsets[index]);
        }
    }

    /// <summary>Gets the height of the words' first line.</summary>
    private float FirstLine()
    {
        if (_text is not RichTextLabel rich)
        {
            return _text.GetCombinedMinimumSize().Y;
        }

        string kind = _italic ? "italics" : "normal";
        return rich.GetThemeFont(kind + "_font").GetHeight(rich.GetThemeFontSize(kind + "_font_size"));
    }
}
