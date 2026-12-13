using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A dialog over a dimmed backdrop that takes every click.</summary>
/// <remarks>
/// <para>Purpose: The knocked-out and match-over dialogs close only by an explicit choice, and the map, bar and console take no input while one is open.</para>
/// <para>When to use: Derive, add content to <see cref="Body"/> in the constructor, and call <see cref="Open"/>.</para>
/// <para>Expected outcome: A hidden full-screen control with a centered panel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal abstract partial class ModalDialog : Control
{
    /// <summary>The panel's content.</summary>
    /// <remarks>
    /// <para>Purpose: Derived dialogs add their labels and buttons here.</para>
    /// <para>When to use: In the constructor of a derived dialog.</para>
    /// <para>Expected outcome: An empty column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected VBoxContainer Body { get; } = new();

    /// <summary>Builds the backdrop and the centered panel.</summary>
    /// <remarks>
    /// <para>Purpose: The backdrop stops the mouse, so nothing below it is clicked.</para>
    /// <para>When to use: By the derived constructors.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected ModalDialog()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var backdrop = new ColorRect { Color = new Color(0f, 0f, 0f, 0.5f), MouseFilter = MouseFilterEnum.Ignore };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(380f, 0f) };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        panel.AddThemeStyleboxOverride("panel", box);
        var margin = new MarginContainer();
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 18);
        }

        Body.AddThemeConstantOverride("separation", 12);
        margin.AddChild(Body);
        panel.AddChild(margin);
        center.AddChild(panel);
        AddChild(center);
    }

    /// <summary>Shows the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Opens it above everything else of the interface.</para>
    /// <para>When to use: When the host's view says that the seat is out or the match is over.</para>
    /// <para>Expected outcome: The dialog is visible and in front.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Open()
    {
        Visible = true;
        MoveToFront();
    }

    /// <summary>Hides the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Closes it after the player's choice.</para>
    /// <para>When to use: By the derived dialogs when a button is pressed.</para>
    /// <para>Expected outcome: The dialog is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close() => Visible = false;
}
