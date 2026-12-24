using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>One commander's card on the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: The reference's card: the seat's dot, its name in bold with an ellipsis, the status chip, the cost on the right, and under the chip the detail of a time-out. A knocked-out card is dimmed and its name is struck through.</para>
/// <para>When to use: One for each AI seat, owned by <see cref="CommandersTab"/>, which gives it new words through <see cref="Show"/> and never builds it again for the same seat.</para>
/// <para>Expected outcome: The row changes its labels in place, so the clock of a planning card moves without new nodes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class CommanderCardRow : PanelContainer
{
    /// <summary>The seat's dot.</summary>
    private readonly Panel _dot = new() { Name = "CardDot", CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The seat's name.</summary>
    private readonly Label _name = new() { Name = "CardName", SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, ClipText = true, MouseFilter = MouseFilterEnum.Pass };

    /// <summary>The status chip.</summary>
    private readonly Label _chip = new() { Name = "CardChip", MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The seat's cost.</summary>
    private readonly Label _cost = new() { Name = "CardCost", MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The line under a timed-out card.</summary>
    private readonly Label _detail = new() { Name = "CardDetail", AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The button that opens the commander's popover.</summary>
    private readonly Button _summary = new() { Name = "CardSummary", FocusMode = FocusModeEnum.None, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, (float)ChromeMetrics.ButtonSide) };

    /// <summary>The seat that the row shows.</summary>
    private SeatId _seat;

    /// <summary>Raised when the player presses the card's button.</summary>
    /// <remarks>
    /// <para>Purpose: The row does not know the popover. It gives the seat and the button, which the popover anchors to.</para>
    /// <para>When to use: Subscribed by <see cref="CommandersTab"/>.</para>
    /// <para>Expected outcome: Raised for each press of an enabled button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<SeatId, Control>? SummaryPressed;

    /// <summary>Whether the card only shows, with its button disabled.</summary>
    /// <remarks>
    /// <para>Purpose: A joined player reads another computer's commanders and cannot change them.</para>
    /// <para>When to use: When the card is built and when the tab becomes read-only.</para>
    /// <para>Expected outcome: The button is disabled and ignores the mouse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ReadOnly { get; set; }

    /// <summary>Whether the card ignores presses while a replay is on, with nothing hidden.</summary>
    /// <remarks>
    /// <para>Purpose: A replay shows past turns, so the card's summary opens no popover.</para>
    /// <para>When to use: When a replay of the running match starts or ends.</para>
    /// <para>Expected outcome: The button is disabled and ignores the mouse until the next <see cref="Show"/>, which reads this flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Inert { get; set; }

    /// <summary>The seat that the row shows.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tab find the row of a seat.</para>
    /// <para>When to use: By <see cref="CommandersTab"/>.</para>
    /// <para>Expected outcome: The seat given to <see cref="Build"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId Seat => _seat;

    /// <summary>Builds a row for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the card in the reference's grid: the dot, then the name and chip, with the cost at the right of the name.</para>
    /// <para>When to use: When a seat first appears on the tab.</para>
    /// <para>Expected outcome: A row in the seat's colour, with empty words until <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <returns>The row.</returns>
    public static CommanderCardRow Build(SeatId seat)
    {
        var row = new CommanderCardRow { _seat = seat, Name = "Commander" + seat.Number };
        row.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthTop = 1, ContentMarginTop = 8f, ContentMarginBottom = 8f });
        var round = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(SeatPalettes.Of(seat).Map) };
        round.SetCornerRadiusAll(5);
        row._dot.AddThemeStyleboxOverride("panel", round);
        row._name.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        foreach (Label label in new[] { row._chip, row._cost, row._detail })
        {
            label.AddThemeFontSizeOverride("font_size", 11);
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        }

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 8);
        top.AddChild(row._dot);
        top.AddChild(row._name);
        top.AddChild(row._cost);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(top);
        var under = new HBoxContainer();
        under.AddThemeConstantOverride("separation", 8);
        under.AddChild(new Control { CustomMinimumSize = new Vector2(10f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        under.AddChild(row._chip);
        column.AddChild(under);
        var detailRow = new HBoxContainer();
        detailRow.AddThemeConstantOverride("separation", 8);
        detailRow.AddChild(new Control { CustomMinimumSize = new Vector2(10f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        row._detail.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        detailRow.AddChild(row._detail);
        column.AddChild(detailRow);
        row._summary.AddThemeFontSizeOverride("font_size", 12);
        foreach (string state in new[] { "normal", "hover", "pressed", "focus", "disabled" })
        {
            var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(state == "hover" ? ChromeColors.Accent : ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(4);
            row._summary.AddThemeStyleboxOverride(state, box);
        }

        row._summary.Pressed += () => row.SummaryPressed?.Invoke(seat, row._summary);
        var buttonRow = new HBoxContainer();
        buttonRow.AddThemeConstantOverride("separation", 8);
        buttonRow.AddChild(new Control { CustomMinimumSize = new Vector2(10f, 0f), MouseFilter = MouseFilterEnum.Ignore });
        buttonRow.AddChild(row._summary);
        row._summary.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        column.AddChild(buttonRow);
        row.AddChild(column);
        return row;
    }

    /// <summary>Gives the row its words.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the card. The name's tip is the full name, as in the reference.</para>
    /// <para>When to use: After each change of the model and about four times a second for the clock.</para>
    /// <para>Expected outcome: The labels change only when their text does. A knocked-out card is dimmed and its name is struck through, which Godot labels cannot do, so the name turns muted instead.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="card">The card.</param>
    /// <param name="now">The time now.</param>
    public void Show(CommanderCard card, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(card);
        CommanderCardText text = card.Text(now);
        if (_name.Text != card.Name)
        {
            _name.Text = card.Name;
            _name.SetTip(card.Name);
        }

        SetText(_chip, text.Chip);
        SetText(_cost, card.CostText);
        SetText(_detail, text.Detail ?? string.Empty);
        _detail.Visible = text.Detail is not null;
        SetText(_summary, card.Summary);
        _summary.Disabled = ReadOnly || Inert || text.SummaryDisabled;
        _summary.MouseFilter = ReadOnly || Inert ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        Modulate = text.Dimmed ? new Color(1f, 1f, 1f, 0.55f) : Colors.White;
    }

    /// <summary>Sets a label's text only when it changed.</summary>
    /// <remarks>
    /// <para>Purpose: Spares the layout a pass for every frame that brings the same words.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The label shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="text">The text.</param>
    private static void SetText(Label label, string text)
    {
        if (label.Text != text)
        {
            label.Text = text;
        }
    }

    /// <summary>Sets a button's text only when it changed.</summary>
    /// <remarks>
    /// <para>Purpose: Spares the layout a pass for every frame that brings the same words.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The button shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="text">The text.</param>
    private static void SetText(Button button, string text)
    {
        if (button.Text != text)
        {
            button.Text = text;
        }
    }
}
