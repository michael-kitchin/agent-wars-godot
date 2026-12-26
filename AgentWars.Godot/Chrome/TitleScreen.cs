using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The screen the client opens on: the name of the game and a column of buttons.</summary>
/// <remarks>
/// <para>Purpose: Lets the player choose between a new game, a recording, Settings and Quit before any match exists.</para>
/// <para>When to use: At the start of the client, and when the new-game screen goes Back.</para>
/// <para>Expected outcome: Raises <see cref="Chosen"/> with the button's action. Up and Down move between the buttons and Enter chooses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TitleScreen : Control
{
    /// <summary>The first button, which takes focus whenever the screen shows.</summary>
    /// <summary>The dark ground, which fades to a scrim when the map behind it is drawn.</summary>
    private readonly ColorRect _scrim = new() { MouseFilter = MouseFilterEnum.Ignore };

    private Tween? _fade;

    private readonly AgentWars.Godot.Chrome.Progress.WorkSpinner _backdropWork = new();

    private Button? _first;

    /// <summary>The column that holds the name and the buttons.</summary>
    private VBoxContainer? _column;

    /// <summary>The part of the column that holds the tagline, the name and the spacer.</summary>
    private readonly VBoxContainer _head = new();

    /// <summary>The part of the column that holds the buttons.</summary>
    private readonly VBoxContainer _entries = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The buttons' scroll, which only a window below the smallest size uses.</summary>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };

    /// <summary>The footer's line.</summary>
    private readonly HBoxContainer _footer = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The buttons of the entries, in order.</summary>
    private readonly List<Button> _buttons = [];

    /// <summary>The buttons to show.</summary>
    public System.Collections.Immutable.ImmutableArray<TitleEntry> Entries { get; init; } = TitleModel.Entries;

    /// <summary>Raised when a button is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client which button was chosen.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Carries the button's action.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<TitleAction>? Chosen;

    /// <summary>Builds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the dark ground, the tagline, the name, the buttons and the footer.</para>
    /// <para>When to use: Called by Godot when the node enters the tree.</para>
    /// <para>Expected outcome: The first button has focus.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scrim.Color = ChromeTheme.ToColor(ChromeColors.Bar);
        _scrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_scrim);
        var column = new VBoxContainer { Position = new Vector2(96f, TitleLayout.Top), CustomMinimumSize = new Vector2(420f, 0f) };
        column.AddThemeConstantOverride("separation", (int)TitleLayout.FullGap);
        _head.AddThemeConstantOverride("separation", (int)TitleLayout.FullGap);
        var tagline = new Label { Text = TitleModel.Tagline };
        tagline.AddThemeFontSizeOverride("font_size", 13);
        tagline.AddThemeFontOverride("font", ChromeTheme.Bold);
        tagline.AddThemeColorOverride("font_color", new Color(0.45f, 0.8f, 0.75f));
        _head.AddChild(tagline);
        var name = new Label { Text = TitleModel.Name };
        name.AddThemeFontSizeOverride("font_size", 56);
        name.AddThemeFontOverride("font", ChromeTheme.Bold);
        _head.AddChild(name);
        _head.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 14f) });
        column.AddChild(_head);
        _scroll.AddChild(_entries);
        column.AddChild(_scroll);
        _column = column;
        AddEntries(Entries);
        AddChild(column);
        var footer = ChromeLabels.Muted(TitleModel.Footer(ClientVersion.Informational));
        _footer.AddThemeConstantOverride("separation", 8);
        _footer.AddChild(footer);
        _backdropWork.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _footer.AddChild(_backdropWork);
        _footer.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        _footer.OffsetLeft = 96f;
        _footer.OffsetTop = -TitleLayout.FooterRise;
        AddChild(_footer);
        Resized += Arrange;
        VisibilityChanged += FocusFirst;
        Arrange();
        FocusFirst();
    }

    /// <summary>Says whether the map behind the screen is loading.</summary>
    /// <remarks>
    /// <para>Purpose: A 16 px spinner at the end of the footer shows when the load takes more than 2 seconds. It is decoration: it takes no mouse, blocks no button and shows nothing when the load fails.</para>
    /// <para>When to use: When the backdrop starts, ends or fails to load.</para>
    /// <para>Expected outcome: The spinner follows the rule of <see cref="AgentWars.Presentation.Progress.ProgressLook"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="loading">True while the map loads.</param>
    public void SetBackdropLoading(bool loading) => _backdropWork.Track(loading);

    /// <summary>Lets the map behind the screen show faintly, or hides it again.</summary>
    /// <remarks>
    /// <para>Purpose: Board 1 shows the map under a dark scrim. The ground is opaque until the map is drawn, then fades to the scrim, at once under reduced motion.</para>
    /// <para>When to use: When the backdrop is drawn, fails or is closed.</para>
    /// <para>Expected outcome: The ground's opacity is <see cref="AgentWars.Presentation.Lobby.TitleBackdropChoice.ScrimAlpha"/> with the map and 1 without.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drawn">Whether the map is drawn behind the screen.</param>
    public void SetBackdropDrawn(bool drawn)
    {
        float alpha = drawn ? AgentWars.Presentation.Lobby.TitleBackdropChoice.ScrimAlpha : 1f;
        _fade?.Kill();
        Color now = _scrim.Color;
        if (MotionSetting.Reduced || !IsInsideTree())
        {
            _scrim.Color = new Color(now, alpha);
            return;
        }

        _fade = CreateTween();
        _fade.TweenProperty(_scrim, "color:a", alpha, 0.8);
    }

    /// <summary>Replaces the buttons, as when Continue appears.</summary>
    /// <remarks>
    /// <para>Purpose: Continue is found on a worker after the screen shows, so the buttons are rebuilt when it is known.</para>
    /// <para>When to use: When the entries change.</para>
    /// <para>Expected outcome: The first button is the new first entry. It takes focus only while the focus was still on the old first button or nowhere, so a player who already moved the focus keeps it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The new entries.</param>
    public void SetEntries(System.Collections.Immutable.ImmutableArray<TitleEntry> entries)
    {
        if (_column is null)
        {
            return;
        }

        Control? focused = GetViewport()?.GuiGetFocusOwner();
        bool keepFocus = focused is null || ReferenceEquals(focused, _first) || !_buttons.Contains(focused);
        foreach (Button old in _buttons)
        {
            _entries.RemoveChild(old);
            old.QueueFree();
        }

        _buttons.Clear();
        AddEntries(entries);
        Arrange();
        if (keepFocus)
        {
            FocusFirst();
        }
    }

    /// <summary>Adds a button for each entry.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the buttons in order and remembers the first.</para>
    /// <para>When to use: When the screen is built and when its entries change.</para>
    /// <para>Expected outcome: One button for each entry at the end of the entries' box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The entries.</param>
    private void AddEntries(System.Collections.Immutable.ImmutableArray<TitleEntry> entries)
    {
        foreach (TitleEntry entry in entries)
        {
            Button button = EntryButton(entry);
            _buttons.Add(button);
            _entries.AddChild(button);
        }

        _first = _buttons.Count > 0 ? _buttons[0] : null;
    }

    /// <summary>Places the column so that it never meets the footer.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="TitleLayout"/> to the column and its buttons.</para>
    /// <para>When to use: When the screen is built, resized or gets new entries.</para>
    /// <para>Expected outcome: The column's top, the buttons' height and gap, and the scroll's height follow the rule. The buttons scroll only
    /// below the smallest window.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Arrange()
    {
        if (_column is null)
        {
            return;
        }

        float head = _head.GetCombinedMinimumSize().Y + TitleLayout.FullGap;
        float footer = _footer.GetCombinedMinimumSize().Y;
        TitleLayout layout = TitleLayout.For(Size.Y, head, _buttons.Count, footer);
        _column.Position = new Vector2(_column.Position.X, layout.ColumnTop);
        _entries.AddThemeConstantOverride("separation", (int)layout.EntryGap);
        foreach (Button button in _buttons)
        {
            button.CustomMinimumSize = new Vector2(0f, layout.EntryHeight);
        }

        _scroll.VerticalScrollMode = layout.Scrolls ? ScrollContainer.ScrollMode.Auto : ScrollContainer.ScrollMode.Disabled;
        float room = TitleLayout.EntriesEnd(Size.Y, footer) - layout.ColumnTop - head;
        _scroll.CustomMinimumSize = new Vector2(0f, layout.Scrolls ? Math.Max(layout.EntryHeight, room) : 0f);

        // The column is not in a container, so it keeps its old height until it is told to shrink.
        _column.ResetSize();
    }

    /// <summary>Gives the first button focus while the screen shows.</summary>
    /// <remarks>
    /// <para>Purpose: Up, Down and Enter work at once, also after the new-game screen goes Back.</para>
    /// <para>When to use: When the screen is built and each time it shows or hides.</para>
    /// <para>Expected outcome: The first button has focus while the screen is visible. A hidden screen takes none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void FocusFirst()
    {
        if (_first is not null && IsVisibleInTree())
        {
            _first.GrabFocus();
        }
    }

    /// <summary>Builds one button with its caption at the right.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the wide row of the reference mockup.</para>
    /// <para>When to use: Once for each entry.</para>
    /// <para>Expected outcome: A button that raises <see cref="Chosen"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry.</param>
    private Button EntryButton(TitleEntry entry)
    {
        var button = new Button { Name = entry.Action.ToString(), Text = entry.Label, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(0f, TitleLayout.FullEntry) };
        button.AddThemeFontSizeOverride("font_size", 17);
        StyleBoxFlat Box(RgbColor fill, RgbColor border)
        {
            var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(fill), BorderColor = ChromeTheme.ToColor(border), ContentMarginLeft = 10f, ContentMarginRight = 14f };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(5);
            return box;
        }

        StyleBoxFlat calm = Box(ChromeColors.Panel, ChromeColors.Border);
        StyleBoxFlat lit = Box(ChromeColors.ButtonFace, ChromeColors.ButtonBorder);
        button.AddThemeStyleboxOverride("normal", calm);
        button.AddThemeStyleboxOverride("hover", lit);
        button.AddThemeStyleboxOverride("pressed", lit);
        button.AddThemeStyleboxOverride("focus", lit);
        button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        if (entry.IsNew)
        {
            // The mockup shows only the NEW tag at the right of a multiplayer button, so the caption moves into the tip.
            Control tag = NetworkFields.NewTag();
            tag.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight, LayoutPresetMode.Minsize);
            tag.OffsetRight = -14f;
            tag.OffsetLeft = tag.OffsetRight - tag.GetCombinedMinimumSize().X;
            button.AddChild(tag);
            button.TooltipText = entry.Caption;
        }
        else if (entry.Caption.Length > 0)
        {
            var caption = ChromeLabels.Muted(entry.Caption);
            caption.HorizontalAlignment = HorizontalAlignment.Right;
            caption.MouseFilter = MouseFilterEnum.Ignore;
            caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            caption.OffsetRight = -14f;
            caption.VerticalAlignment = VerticalAlignment.Center;
            button.AddChild(caption);
        }

        button.Pressed += () => Chosen?.Invoke(entry.Action);
        return button;
    }
}
