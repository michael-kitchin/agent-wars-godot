using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A dialog over a dimmed backdrop that takes every click.</summary>
/// <remarks>
/// <para>Purpose: The knocked-out and stopped dialogs close only by an explicit choice, and the map, bar and console take no input while one is open.</para>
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

    /// <summary>The container that centers the panel.</summary>
    private readonly CenterContainer _center = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Gives the rectangle that the panel centers in, or null for the whole window.</summary>
    /// <remarks>
    /// <para>Purpose: A dialog that belongs to the map stands in the middle of the visible map, as the reference's <c>attachFrameToVisibleMap</c> does, and not behind the console. The backdrop still covers the whole window.</para>
    /// <para>When to use: Set once by the owner, and read each frame by <see cref="PlaceInArea"/>.</para>
    /// <para>Expected outcome: Null by default, which centers in the whole window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<Rect2>? Area { get; set; }

    /// <summary>Moves the centered panel into <see cref="Area"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the panel centered in the visible map while the window or the console changes size.</para>
    /// <para>When to use: Each frame that the dialog is visible, by a derived dialog.</para>
    /// <para>Expected outcome: The center container fills the area, or the whole window when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected void PlaceInArea()
    {
        if (Area is null)
        {
            return;
        }

        Rect2 area = Area();
        _center.SetAnchorsPreset(LayoutPreset.TopLeft);
        _center.Position = area.Position;
        _center.Size = area.Size;
    }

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
        _center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300f, 0f) };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        panel.AddThemeStyleboxOverride("panel", box);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 32);
        margin.AddThemeConstantOverride("margin_right", 32);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        Body.AddThemeConstantOverride("separation", 16);
        margin.AddChild(Body);
        panel.AddChild(margin);
        _center.AddChild(panel);
        AddChild(_center);
    }

    /// <summary>Makes the heading of a dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>.game-over-box p</c>: 1.1 rem, semibold and centered.</para>
    /// <para>When to use: For the first line of a dialog.</para>
    /// <para>Expected outcome: A label of 18 px.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null for a label that is filled later.</param>
    protected static Label Heading(string? text = null)
    {
        var label = new Label { Text = text ?? string.Empty, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", 18);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        return label;
    }

    /// <summary>Makes a line of body text of a dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's 14 px regular copy under a heading, centered.</para>
    /// <para>When to use: For the sentences of a dialog.</para>
    /// <para>Expected outcome: A wrapping label of 14 px.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    protected static Label Copy()
    {
        var label = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(300f, 0f) };
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    /// <summary>Makes a dialog button.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's dialog buttons have 0.5 rem and 1 rem of padding and 14 px text.</para>
    /// <para>When to use: For the buttons of a dialog.</para>
    /// <para>Expected outcome: A button with room around its text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="name">The control's name.</param>
    protected static Button DialogButton(string text, string name)
    {
        var button = new Button { Text = text, Name = name, CustomMinimumSize = new Vector2(0f, 34f) };
        button.AddThemeFontSizeOverride("font_size", 14);
        foreach (string state in new[] { "normal", "focus" })
        {
            button.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonFace, 16, 8));
        }

        foreach (string state in new[] { "hover", "pressed" })
        {
            button.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonHover, 16, 8));
        }

        return button;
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
