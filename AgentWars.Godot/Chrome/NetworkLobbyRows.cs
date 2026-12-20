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

/// <summary>Builds the lines of the multiplayer lobby.</summary>
/// <remarks>
/// <para>Purpose: Draws a seat row and an option row from the model's view. Nothing here decides: a control is enabled only by the flag the model gave it.</para>
/// <para>When to use: By <see cref="NetworkLobbyScreen"/> each time the lobby changes.</para>
/// <para>Expected outcome: Controls that the screen adds to its own boxes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NetworkLobbyRows
{
    /// <summary>Builds the line of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's flag, who sits there, its kind, its home, its status and the actions that the model allows for this player.</para>
    /// <para>When to use: For each row of the view.</para>
    /// <para>Expected outcome: One line. A home that the player may pick is a drop-down with the homes that others hold disabled, and otherwise a text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="choices">The homes to pick from, or none.</param>
    /// <param name="currentHome">The ID of the seat's home, or null.</param>
    /// <param name="actions">Where the row's buttons report.</param>
    /// <param name="kinds">The buttons that change what the seat is, for the host player, or none.</param>
    public static Control Row(LobbySeatRow row, ImmutableArray<HomeChoice> choices, string? currentHome, LobbyRowActions actions, ImmutableArray<SeatKindChoice> kinds = default)
    {
        var line = new HBoxContainer { Name = "Seat" + row.Number, CustomMinimumSize = new Vector2(0f, 32f) };
        line.AddThemeConstantOverride("separation", 8);
        var badge = new SeatBadge();
        badge.Show(row.Number);
        line.AddChild(badge);
        var who = new VBoxContainer { CustomMinimumSize = new Vector2(150f, 0f), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        who.AddThemeConstantOverride("separation", 0);
        var player = new Label { Text = row.Player, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, ClipText = true };
        if (row.IsYou)
        {
            player.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        who.AddChild(player);
        if (row.Commander.Length > 0)
        {
            Label commander = Small(row.Commander, ChromeColors.MutedText);
            commander.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            commander.ClipText = true;
            commander.AutowrapMode = TextServer.AutowrapMode.Off;
            commander.CustomMinimumSize = new Vector2(150f, 0f);
            who.AddChild(commander);
        }

        line.AddChild(who);
        line.AddChild(new Label { Text = row.Seat, CustomMinimumSize = new Vector2(78f, 0f) });
        line.AddChild(row.Controls.CanPickHome && !choices.IsDefaultOrEmpty ? Homes(row, choices, currentHome, actions) : new Label { Text = row.Home, CustomMinimumSize = new Vector2(240f, 0f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, TooltipText = row.Home });
        Label status = Small(row.Status, ToneColor(row.Tone));
        status.CustomMinimumSize = new Vector2(96f, 0f);
        line.AddChild(status);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, CustomMinimumSize = new Vector2(150f, 0f) };
        buttons.AddThemeConstantOverride("separation", 6);
        AddButton(buttons, "Take seat", row.Controls.CanTake, () => actions.Take(row.Number));
        AddButton(buttons, "Leave seat", row.Controls.CanLeave, actions.Leave);
        AddButton(buttons, "Release", row.Controls.CanRelease, () => actions.Release(row.Number));
        AddButton(buttons, "Remove", row.Controls.CanRemove, () => actions.Remove(row.Number));
        line.AddChild(buttons);
        if (kinds.IsDefaultOrEmpty || actions.Kind is not { } change)
        {
            return line;
        }

        var kindLine = new HBoxContainer { Name = "SeatKinds" + row.Number, Alignment = BoxContainer.AlignmentMode.End };
        kindLine.AddThemeConstantOverride("separation", 6);
        foreach (SeatKindChoice choice in kinds)
        {
            AddButton(kindLine, choice.Label, true, () => change(row.Number, choice.Becomes));
        }

        var stack = new VBoxContainer { Name = "SeatBlock" + row.Number };
        stack.AddThemeConstantOverride("separation", 2);
        stack.AddChild(line);
        stack.AddChild(kindLine);
        return stack;
    }

    /// <summary>Builds one line of the options.</summary>
    /// <remarks>
    /// <para>Purpose: A guest reads the options and cannot change them.</para>
    /// <para>When to use: For each option row of the view.</para>
    /// <para>Expected outcome: A label and its value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="option">The option row.</param>
    /// <param name="cycle">What pressing the value does, or null when the player cannot change it. An editable row shows its value as a button.</param>
    public static Control Option(HostLobbyOptionRow option, Action<string>? cycle = null)
    {
        var line = new HBoxContainer { Name = "Option" + option.Key };
        line.AddThemeConstantOverride("separation", 8);
        var label = new Label { Text = option.Label, CustomMinimumSize = new Vector2(250f, 0f), TooltipText = option.Tip };
        label.AddThemeFontSizeOverride("font_size", 13);
        var value = new Label { Text = option.Value, TooltipText = option.Tip };
        value.AddThemeFontSizeOverride("font_size", 13);
        value.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        line.AddChild(label);
        if (option.Editable && cycle is not null)
        {
            var button = new Button { Text = option.Value, TooltipText = option.Tip, Name = "Cycle" + option.Key };
            button.AddThemeFontSizeOverride("font_size", 13);
            button.Pressed += () => cycle(option.Key);
            line.AddChild(button);
            return line;
        }

        line.AddChild(value);
        return line;
    }

    /// <summary>Makes a label of the small size.</summary>
    /// <remarks>
    /// <para>Purpose: Notes and statuses share one look.</para>
    /// <para>When to use: When such a label is made.</para>
    /// <para>Expected outcome: A label.</para>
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

    /// <summary>Gives the color of a status.</summary>
    /// <remarks>
    /// <para>Purpose: Ready is green, waiting is the accent and the rest is muted.</para>
    /// <para>When to use: When a status label is made.</para>
    /// <para>Expected outcome: A color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tone">The tone of the model.</param>
    private static RgbColor ToneColor(SeatTone tone) => tone switch
    {
        SeatTone.Ready => ChromeColors.ReadyMark,
        SeatTone.Waiting => ChromeColors.Selection,
        _ => ChromeColors.MutedText,
    };

    /// <summary>Adds a button to a line only when the model allows it.</summary>
    /// <remarks>
    /// <para>Purpose: A control that the model does not allow is not drawn.</para>
    /// <para>When to use: For each action of a row.</para>
    /// <para>Expected outcome: A button, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="text">The button's text.</param>
    /// <param name="allowed">The model's flag.</param>
    /// <param name="press">What it does.</param>
    private static void AddButton(HBoxContainer line, string text, bool allowed, Action press)
    {
        if (!allowed)
        {
            return;
        }

        var button = new Button { Text = text, Name = text.Replace(" ", string.Empty, StringComparison.Ordinal) };
        button.Pressed += press;
        line.AddChild(button);
    }

    /// <summary>Builds the drop-down of the homes that a player may pick.</summary>
    /// <remarks>
    /// <para>Purpose: A home that another seat holds is shown with its player and cannot be picked.</para>
    /// <para>When to use: For a row whose model allows picking.</para>
    /// <para>Expected outcome: A drop-down with the seat's home selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="choices">The choices.</param>
    /// <param name="currentHome">The ID of the seat's home, or null.</param>
    /// <param name="actions">Where the pick reports.</param>
    private static OptionButton Homes(LobbySeatRow row, ImmutableArray<HomeChoice> choices, string? currentHome, LobbyRowActions actions)
    {
        var homes = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(240f, 0f), FitToLongestItem = false, ClipText = true, Name = "Home" };
        homes.ItemSelected += index => homes.TooltipText = homes.GetItemText((int)index);
        homes.AddItem("Choose a home region…", -1);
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
