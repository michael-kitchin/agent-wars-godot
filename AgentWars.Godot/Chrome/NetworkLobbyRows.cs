using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>What a row of the multiplayer lobby asks for.</summary>
/// <remarks>
/// <para>Purpose: Gives the rows one place to report to, so that a row builder holds no event of its own.</para>
/// <para>When to use: Built by <see cref="NetworkLobbyScreen"/> and passed to <see cref="NetworkLobbyRows.Row"/>.</para>
/// <para>Expected outcome: Each member does what its name says on the screen's events.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Take">Takes the seat with this number.</param>
/// <param name="Leave">Gives up the player's own seat.</param>
/// <param name="Pick">Picks a home for the seat with this number.</param>
/// <param name="Release">Releases the seat of an away player.</param>
/// <param name="Remove">Asks to remove the player of the seat.</param>
/// <param name="Kind">Changes what the seat with this number is, for the host player.</param>
internal sealed record LobbyRowActions(Action<int> Take, Action Leave, Action<int, string> Pick, Action<int> Release, Action<int> Remove)
{
    /// <summary>Changes what a seat is, or null for a guest.</summary>
    public Action<int, LobbySeatKindInput>? Kind { get; init; }
}

/// <summary>What one seat row shows besides the model's row.</summary>
/// <remarks>
/// <para>Purpose: Bundles the pieces that the screen works out for a row: the homes to pick from, the seat's kind choices and the host player's commander button.</para>
/// <para>When to use: Built by the seat table for each row and passed to <see cref="NetworkLobbyRows.Row"/>.</para>
/// <para>Expected outcome: Empty parts for a control that this player may not use.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Homes">The homes this seat may pick from, or empty.</param>
/// <param name="CurrentHome">The seat's home id, or null.</param>
/// <param name="Kinds">What the seat's kind drop-down offers, or empty when the kind is fixed.</param>
/// <param name="CommanderButton">The button that opens the commander pop-over, or null.</param>
internal sealed record SeatRowParts(ImmutableArray<HomeChoice> Homes, string? CurrentHome, ImmutableArray<SeatKindChoice> Kinds, Control? CommanderButton)
{
    /// <summary>Whether the table is narrow, so the commander sits under the player's name and has no column.</summary>
    public bool Compact { get; init; }

    /// <summary>Whether the table has a column for the row's own buttons.</summary>
    public bool HasActions { get; init; }
}

/// <summary>Builds the lines of the multiplayer lobby's seat table.</summary>
/// <remarks>
/// <para>Purpose: Draws the table's heading and a seat row from the model's view, with the columns Player, Seat, Home region, Commander and Status. Nothing here decides: a control is enabled only by the flag the model gave it.</para>
/// <para>When to use: By <see cref="NetworkSeatTable"/> each time the lobby changes.</para>
/// <para>Expected outcome: Controls that the table adds to its own box.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NetworkLobbyRows
{
    /// <summary>The narrowest and the stretch of each column: Player, Seat, Home region, Commander and Status.</summary>
    private static readonly (float Min, float Ratio)[] Columns = [(104f, 2.2f), (100f, 1.6f), (104f, 2.6f), (88f, 2f), (96f, 1.5f)];

    /// <summary>The width of the column of the row's own buttons.</summary>
    private const float ActionWidth = NetworkLobbyColumns.ActionColumnWidth;

    /// <summary>The index of the commander's column.</summary>
    private const int CommanderColumn = 3;

    /// <summary>Builds the heading line of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the columns in small capitals, on the same widths as the rows.</para>
    /// <para>When to use: Once, when the table is built.</para>
    /// <para>Expected outcome: A line of five labels, or four when the table is compact, and a spacer for the buttons when there are any.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="compact">Whether the commander has no column of its own.</param>
    /// <param name="hasActions">Whether the rows have buttons of their own.</param>
    public static Control Heading(bool compact, bool hasActions)
    {
        var line = new HBoxContainer { Name = "SeatHeading" };
        line.AddThemeConstantOverride("separation", 4);
        string[] names = ["Player", "Seat", "Home region", "Commander", "Status"];
        for (int index = 0; index < names.Length; index++)
        {
            if (compact && index == CommanderColumn)
            {
                continue;
            }

            Label caps = NetworkFields.Caps(names[index]);
            Place(caps, index, compact);
            if (index == 0)
            {
                caps.CustomMinimumSize = new Vector2(PlayerMin(compact), 0f);
            }

            line.AddChild(caps);
        }

        if (hasActions)
        {
            line.AddChild(new Control { CustomMinimumSize = new Vector2(ActionWidth, 0f) });
        }

        return line;
    }

    /// <summary>Builds the line of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's colored number, who sits there, its kind, its home, its commander, its status and the buttons that the model allows for this player.</para>
    /// <para>When to use: For each seat that is not closed.</para>
    /// <para>Expected outcome: One line. A kind or home that the player may change is a drop-down in the line, and the line has no second row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The model's row.</param>
    /// <param name="parts">The homes, the kind choices and the commander button.</param>
    /// <param name="actions">Where the row reports.</param>
    public static Control Row(LobbySeatRow row, SeatRowParts parts, LobbyRowActions actions)
    {
        var line = new HBoxContainer { Name = "Seat" + row.Number, CustomMinimumSize = new Vector2(0f, parts.Compact ? 62f : 46f) };
        line.AddThemeConstantOverride("separation", 4);
        var who = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        who.AddThemeConstantOverride("separation", 8);
        who.AddChild(Swatch(row.Number));
        var player = new Label { Text = row.Player, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = row.Player };
        if (row.IsYou)
        {
            player.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        who.AddChild(player);
        Control commanderCell = parts.CommanderButton ?? Muted(row.Commander);
        if (parts.Compact)
        {
            // The commander goes under the name, in a column of its own height.
            var stack = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            stack.AddThemeConstantOverride("separation", 2);
            stack.AddChild(who);
            commanderCell.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            stack.AddChild(commanderCell);
            Place(stack, 0, true);
            stack.CustomMinimumSize = new Vector2(PlayerMin(true), 0f);
            line.AddChild(stack);
        }
        else
        {
            Place(who, 0, false);
            who.CustomMinimumSize = new Vector2(PlayerMin(false), 0f);
            line.AddChild(who);
        }

        line.AddChild(Place<Control>(parts.Kinds.IsDefaultOrEmpty || actions.Kind is null ? Plain(row.Seat) : Kinds(row, parts.Kinds, actions.Kind), 1, parts.Compact));
        line.AddChild(Place<Control>(row.Controls.CanPickHome && !parts.Homes.IsDefaultOrEmpty ? Homes(row, parts.Homes, parts.CurrentHome, actions) : Plain(row.Home), 2, parts.Compact));
        if (!parts.Compact)
        {
            commanderCell.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            line.AddChild(Place(commanderCell, CommanderColumn, false));
        }

        Label status = Small(row.Status, ToneColor(row.Tone));
        status.TooltipText = row.Status;
        status.VerticalAlignment = VerticalAlignment.Center;
        status.AddThemeFontSizeOverride("font_size", 14);
        line.AddChild(Place(status, 4, parts.Compact));
        if (parts.HasActions)
        {
            var buttons = new VBoxContainer { CustomMinimumSize = new Vector2(ActionWidth, 0f), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            buttons.AddThemeConstantOverride("separation", 4);
            AddButton(buttons, "Take seat", row.Controls.CanTake, () => actions.Take(row.Number));
            AddButton(buttons, "Leave seat", row.Controls.CanLeave, actions.Leave);
            AddButton(buttons, "Release", row.Controls.CanRelease, () => actions.Release(row.Number));
            AddButton(buttons, "Remove player", row.Controls.CanRemove, () => actions.Remove(row.Number));
            line.AddChild(buttons);
        }

        var block = new VBoxContainer { Name = "SeatBlock" + row.Number };
        block.AddThemeConstantOverride("separation", 0);
        block.AddChild(line);
        block.AddChild(LobbyParts.Rule());
        return block;
    }

    /// <summary>Makes a small, wrapped text label in a color.</summary>
    /// <remarks>
    /// <para>Purpose: Notes and small values.</para>
    /// <para>When to use: For any text that is smaller than the body.</para>
    /// <para>Expected outcome: A 12 pixel label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="color">The color.</param>
    public static Label Small(string text, RgbColor color)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(color));
        return label;
    }

    /// <summary>Gives a status tone its color.</summary>
    /// <remarks>
    /// <para>Purpose: Ready is green, waiting is amber and the rest is muted.</para>
    /// <para>When to use: For a status label.</para>
    /// <para>Expected outcome: A color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tone">The tone.</param>
    private static RgbColor ToneColor(SeatTone tone) => tone switch
    {
        SeatTone.Ready => ChromeColors.ReadyMark,
        SeatTone.Waiting => ChromeColors.Selection,
        _ => ChromeColors.MutedText,
    };

    /// <summary>Gives the narrowest width of the Player column with its swatch.</summary>
    /// <param name="compact">True when the table is folded.</param>
    private static float PlayerMin(bool compact) => (compact ? NetworkLobbyColumns.CompactColumnMinimums[0] : Columns[0].Min) + NetworkLobbyColumns.SwatchWidth;

    /// <summary>Sizes a control as a cell of a column.</summary>
    /// <remarks>
    /// <para>Purpose: The heading and every row share the same column widths.</para>
    /// <para>When to use: For each cell.</para>
    /// <para>Expected outcome: The control stretches by the column's ratio and is never narrower than its minimum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The control.</param>
    /// <param name="column">The column's index.</param>
    private static T Place<T>(T cell, int column, bool compact)
        where T : Control
    {
        cell.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        cell.SizeFlagsStretchRatio = Columns[column].Ratio;
        cell.CustomMinimumSize = new Vector2(compact ? NetworkLobbyColumns.CompactColumnMinimums[column] : Columns[column].Min, cell.CustomMinimumSize.Y);
        return cell;
    }

    /// <summary>Makes the colored number of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The mockup marks each seat with its side color.</para>
    /// <para>When to use: At the left of a row.</para>
    /// <para>Expected outcome: A 20 pixel square of the seat's map color with its number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    private static PanelContainer Swatch(int seat)
    {
        SeatColors colors = SeatPalettes.Of(new AgentWars.Core.Seats.SeatId(seat));
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(colors.Map), ContentMarginLeft = 0f, ContentMarginRight = 0f, ContentMarginTop = 0f, ContentMarginBottom = 0f };
        box.SetCornerRadiusAll(3);
        var swatch = new PanelContainer { CustomMinimumSize = new Vector2(22f, 22f), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Name = "Swatch" };
        swatch.AddThemeStyleboxOverride("panel", box);
        var number = new Label { Text = seat.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        number.AddThemeFontSizeOverride("font_size", 11);
        number.AddThemeFontOverride("font", ChromeTheme.Bold);
        number.AddThemeColorOverride("font_color", Colors.White);
        swatch.AddChild(number);
        return swatch;
    }

    /// <summary>Makes a plain text cell.</summary>
    /// <remarks>
    /// <para>Purpose: A value that this player may not change.</para>
    /// <para>When to use: For the seat kind and home of a row with no drop-down.</para>
    /// <para>Expected outcome: A clipped label with the whole text in its tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Plain(string text) => new() { Text = text, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, TooltipText = text, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>Makes a muted text cell.</summary>
    /// <remarks>
    /// <para>Purpose: The commander column of a seat with no commander to set up.</para>
    /// <para>When to use: For that cell.</para>
    /// <para>Expected outcome: A muted, clipped label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Muted(string text)
    {
        Label label = Plain(text);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }

    /// <summary>Adds a button when the model allows it.</summary>
    /// <remarks>
    /// <para>Purpose: A control exists only where the model enabled it.</para>
    /// <para>When to use: For each of the row's buttons.</para>
    /// <para>Expected outcome: A small button with its action, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="box">The box.</param>
    /// <param name="text">The button's text.</param>
    /// <param name="allowed">Whether the model allows it.</param>
    /// <param name="press">What it does.</param>
    private static void AddButton(Container box, string text, bool allowed, Action press)
    {
        if (!allowed)
        {
            return;
        }

        var button = new Button { Text = text, Name = text.Replace(" ", string.Empty, StringComparison.Ordinal) };
        button.AddThemeFontSizeOverride("font_size", 12);
        button.Pressed += press;
        box.AddChild(button);
    }

    /// <summary>Makes the seat kind's drop-down.</summary>
    /// <remarks>
    /// <para>Purpose: Human, AI and Closed are choices of one drop-down in the row, as the mockup shows.</para>
    /// <para>When to use: For a seat that the host player may change.</para>
    /// <para>Expected outcome: The seat's own kind is selected. Picking another asks the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="kinds">The choices, the seat's own kind first.</param>
    /// <param name="change">The action that asks the host.</param>
    private static OptionButton Kinds(LobbySeatRow row, ImmutableArray<SeatKindChoice> kinds, Action<int, LobbySeatKindInput> change)
    {
        var pick = new OptionButton { Name = "SeatKind" + row.Number, FitToLongestItem = false, ClipText = true, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        foreach (SeatKindChoice choice in kinds)
        {
            pick.AddItem(choice.Label);
        }

        pick.Select(0);
        pick.ItemSelected += index =>
        {
            if (index > 0)
            {
                change(row.Number, kinds[(int)index].Becomes);
                pick.Select(0);
            }
        };
        return pick;
    }

    /// <summary>Makes the home drop-down of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The player who holds the seat picks a home here. A home that another seat holds is shown and cannot be picked.</para>
    /// <para>When to use: For a seat whose home this player may pick.</para>
    /// <para>Expected outcome: The placeholder shows until a home is picked, and the whole name is in the tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="choices">The homes.</param>
    /// <param name="currentHome">The seat's home id, or null.</param>
    /// <param name="actions">Where the pick reports.</param>
    private static OptionButton Homes(LobbySeatRow row, ImmutableArray<HomeChoice> choices, string? currentHome, LobbyRowActions actions)
    {
        var homes = new OptionButton { FitToLongestItem = false, ClipText = true, Name = "Home", SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        homes.ItemSelected += index => homes.TooltipText = homes.GetItemText((int)index);
        homes.AddItem("Choosing…", -1);
        int selected = 0;
        for (int item = 0; item < choices.Length; item++)
        {
            homes.AddItem(choices[item].Text, item);
            homes.SetItemDisabled(item + 1, choices[item].IsTaken);
            if (string.Equals(choices[item].Home.Id, currentHome, StringComparison.Ordinal))
            {
                selected = item + 1;
            }
        }

        // The placeholder is disabled so that it cannot be picked, and the engine would then move the shown choice to the first home. Select last, so that a seat with no home shows the placeholder.
        homes.SetItemDisabled(0, true);
        homes.Select(selected);
        homes.TooltipText = selected > 0 ? choices[selected - 1].Text : string.Empty;
        homes.ItemSelected += index => actions.Pick(row.Number, choices[(int)index - 1].Home.Id);
        return homes;
    }
}
