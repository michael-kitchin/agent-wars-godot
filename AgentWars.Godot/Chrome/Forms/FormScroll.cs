using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>A scroll area that keeps its scroll bar off the form it holds.</summary>
/// <remarks>
/// <para>Purpose: A vertical scroll bar sits over the right edge of what it scrolls, so a form that has just the width of its controls ends under the bar. This area keeps the bar's width and a gap beside the form while the form scrolls, so no control is ever covered.</para>
/// <para>When to use: Hold every form that may be taller than its dialog in one, and call <see cref="FitHeight"/> whenever the form's size or the window's size changes.</para>
/// <para>Expected outcome: While the form scrolls, the area is as wide as the form, the gap and the bar, so a dialog around it grows to fit them, and otherwise it is as wide as the form, so the margins are equal. With <c>fillsParent</c> the parent's width decides instead, and the form always shrinks by the bar and the gap.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class FormScroll : ScrollContainer
{
    /// <summary>The gap between the form's right edge and the scroll bar.</summary>
    public const float Gap = 8f;

    private readonly Control _form;
    private readonly MarginContainer _pad = new();
    private readonly bool _fillsParent;

    /// <summary>Builds the area around a form.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the form in a margin that keeps the gap.</para>
    /// <para>When to use: Once for each form.</para>
    /// <para>Expected outcome: An area that scrolls vertically only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="form">The form.</param>
    /// <param name="fillsParent">Whether the parent sets the width.</param>
    public FormScroll(Control form, bool fillsParent = false)
    {
        _form = form;
        _fillsParent = fillsParent;
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _pad.AddThemeConstantOverride("margin_right", (int)Gap);
        _pad.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        form.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _pad.AddChild(form);
        AddChild(_pad);
    }

    /// <summary>The width that the scroll bar takes.</summary>
    public float BarWidth => GetVScrollBar().GetCombinedMinimumSize().X;

    /// <summary>Sizes the area to its form's height or the room, whichever is less, and to the width that keeps the bar clear.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that sets an area's minimum size.</para>
    /// <para>When to use: Inside the tree, after the form's rows change and when the window's size changes.</para>
    /// <para>Expected outcome: The minimum height is the form's, capped by <paramref name="room"/>, and a sized area's minimum width holds the form, with the gap and the bar only while it scrolls (<see cref="FormScrollRoom"/>).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="room">The most height the area may take.</param>
    public void FitHeight(float room)
    {
        float height = _form.GetCombinedMinimumSize().Y;
        float width = 0f;
        if (!_fillsParent)
        {
            // A sized scroll keeps room for its bar only while it has one. One that fills its parent keeps the room always.
            float right = FormScrollRoom.RightRoom(height, room, BarWidth, Gap);
            _pad.AddThemeConstantOverride("margin_right", (int)Mathf.Max(0f, right - BarWidth));
            width = _form.GetCombinedMinimumSize().X + right;
        }

        CustomMinimumSize = new Vector2(width, Mathf.Min(height, room));
    }
}
