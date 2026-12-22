using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>A bordered card of the multiplayer lobby: a title bar with a note on its right, a rule and a body.</summary>
/// <remarks>
/// <para>Purpose: The three columns of the lobby are cards of one look (the mockup's panels), so the title bar, the border and the padding are built once.</para>
/// <para>When to use: By the lobby's columns.</para>
/// <para>Expected outcome: A panel that fills its column. Put the content in <see cref="Body"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NetworkCard : PanelContainer
{
    /// <summary>The title label.</summary>
    private readonly Label _title = new() { VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The row of the title and its tag.</summary>
    private readonly HBoxContainer _titleRow = new();

    /// <summary>The padded box that holds the content.</summary>
    private readonly MarginContainer _padding = new();

    /// <summary>Makes a card.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the frame, the title bar and the body.</para>
    /// <para>When to use: Once for each card.</para>
    /// <para>Expected outcome: A card with its title and an empty body. An empty title leaves the title bar out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="title">The title, or empty for none.</param>
    /// <param name="name">The node's name.</param>
    public NetworkCard(string title, string name)
    {
        Name = name;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", NetworkFrame.PanelBox());
        var outer = new VBoxContainer();
        outer.AddThemeConstantOverride("separation", 0);
        AddChild(outer);
        if (title.Length > 0)
        {
            var bar = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 44f) };
            bar.AddThemeConstantOverride("separation", 8);
            _title.Text = title;
            _title.AddThemeFontSizeOverride("font_size", 16);
            _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
            var left = new MarginContainer();
            left.AddThemeConstantOverride("margin_left", 16);
            _titleRow.AddThemeConstantOverride("separation", 10);
            _titleRow.AddChild(_title);
            left.AddChild(_titleRow);
            bar.AddChild(left);
            bar.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            var right = new MarginContainer();
            right.AddThemeConstantOverride("margin_right", 16);
            Aside.AddThemeFontSizeOverride("font_size", 12);
            Aside.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            Aside.VerticalAlignment = VerticalAlignment.Center;
            right.AddChild(Aside);
            bar.AddChild(right);
            outer.AddChild(bar);
            outer.AddChild(LobbyParts.Rule());
        }
        else
        {
            _title.QueueFree();
            Aside.QueueFree();
            _titleRow.QueueFree();
        }

        _padding.AddThemeConstantOverride("margin_left", 16);
        _padding.AddThemeConstantOverride("margin_right", 16);
        _padding.AddThemeConstantOverride("margin_top", 12);
        _padding.AddThemeConstantOverride("margin_bottom", 12);
        _padding.SizeFlagsVertical = SizeFlags.ExpandFill;
        outer.AddChild(_padding);
        Body.SizeFlagsVertical = SizeFlags.ExpandFill;
        Body.AddThemeConstantOverride("separation", 8);
        _padding.AddChild(Body);
    }

    /// <summary>Puts a tag, such as NEW, after the title.</summary>
    /// <remarks>
    /// <para>Purpose: Board 01 marks the join card as new.</para>
    /// <para>When to use: Once, on a card that has a title.</para>
    /// <para>Expected outcome: The tag sits right of the title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tag">The tag.</param>
    public void AddTitleTag(Control tag) => _titleRow.AddChild(tag);

    /// <summary>The note at the right end of the title bar.</summary>
    /// <remarks>
    /// <para>Purpose: Says "4 of 4 filled" and the like.</para>
    /// <para>When to use: Set its Text.</para>
    /// <para>Expected outcome: Muted small text that keeps its whole width, so that it never shows as a stray dot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Label Aside { get; } = new();

    /// <summary>The box that holds the card's content.</summary>
    /// <remarks>
    /// <para>Purpose: A vertical box inside the padding.</para>
    /// <para>When to use: Add the content here.</para>
    /// <para>Expected outcome: Fills the card's height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public VBoxContainer Body { get; } = new();
}
