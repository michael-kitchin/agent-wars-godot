using System.Globalization;
using AgentWars.Core.Text;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console's Players tab, after board 05.</summary>
/// <remarks>
/// <para>Purpose: Draws a card for each seat with its badge, name, detail line and the actions of its row, and the host controls under them. It decides nothing: each text and flag comes from <see cref="PlayersTabModel"/>.</para>
/// <para>When to use: Built once by <see cref="ConsoleFrame"/> and filled by the match's players feed.</para>
/// <para>Expected outcome: The cards follow the last view that <see cref="Show"/> was given. A press raises one event.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class PlayersTab : ScrollContainer
{
    /// <summary>The column inside the scroll.</summary>
    private readonly VBoxContainer _column = new();

    /// <summary>The line under the title.</summary>
    private readonly Label _note = NetworkLobbyRows.Small(string.Empty, ChromeColors.MutedText);

    /// <summary>The cards.</summary>
    private readonly VBoxContainer _cards = new() { Name = "PlayerCards" };

    /// <summary>The host controls and the note about a closed door.</summary>
    private readonly VBoxContainer _controls = new() { Name = "HostControls" };

    /// <summary>Raised with a seat and the new state when the wait switch of a row is pressed.</summary>
    public event Action<int, bool>? WaitToggled;

    /// <summary>Raised with a seat when Release seat is pressed.</summary>
    public event Action<int>? ReleasePressed;

    /// <summary>Raised with a seat when Give to AI is pressed.</summary>
    public event Action<int>? HandToAiPressed;

    /// <summary>Raised with a seat when Remove player is pressed.</summary>
    public event Action<int>? RemovePressed;

    /// <summary>Raised with a seat when Answer is pressed on the row that a question is open for.</summary>
    public event Action<int>? AnswerPressed;

    /// <summary>Raised when a host control is pressed.</summary>
    public event Action<PlayersControlKind>? ControlPressed;

    /// <summary>Builds the empty tab.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the note, the cards and the controls.</para>
    /// <para>When to use: Once, by the console.</para>
    /// <para>Expected outcome: A hidden tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayersTab()
    {
        Name = "PlayersTab";
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        SizeFlagsVertical = SizeFlags.ExpandFill;
        _column.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _column.AddThemeConstantOverride("separation", 10);
        _column.AddChild(_note);
        _cards.AddThemeConstantOverride("separation", 8);
        _column.AddChild(_cards);
        _controls.AddThemeConstantOverride("separation", 8);
        _column.AddChild(_controls);
        AddChild(_column);
    }

    /// <summary>Draws the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who is there and what the person in control may do.</para>
    /// <para>When to use: When a players, pause or commander message or a view arrives.</para>
    /// <para>Expected outcome: One card for each row, and the controls the view lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The tab.</param>
    /// <param name="questionSeat">The seat that a drop question is open for, or null.</param>
    public void Show(PlayersTabView view, int? questionSeat)
    {
        ArgumentNullException.ThrowIfNull(view);
        _note.Text = view.Note;
        Clear(_cards);
        Clear(_controls);
        foreach (PlayersRowView row in view.Rows)
        {
            _cards.AddChild(Card(row, questionSeat == row.Seat));
        }

        if (view.Controls.Length == 0 && view.DoorNote is null)
        {
            return;
        }

        var heading = new Label { Text = "HOST CONTROLS" };
        heading.AddThemeFontSizeOverride("font_size", 12);
        heading.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _controls.AddChild(heading);
        if (view.DoorNote is not null)
        {
            _controls.AddChild(NetworkLobbyRows.Small(view.DoorNote, ChromeColors.ErrorText));
        }

        var buttons = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        buttons.AddThemeConstantOverride("h_separation", 8);
        buttons.AddThemeConstantOverride("v_separation", 8);
        foreach (PlayersControl control in view.Controls)
        {
            PlayersControlKind kind = control.Kind;
            Button button = Make(control.Label, control.Enabled, () => ControlPressed?.Invoke(kind));
            button.Name = kind.ToString();
            button.SetTip(control.Tip);
            buttons.AddChild(button);
        }

        _controls.AddChild(buttons);
    }

    private PanelContainer Card(PlayersRowView row, bool question)
    {
        var card = new PanelContainer { Name = $"PlayerCard{row.Seat}" };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Rail), BorderColor = ChromeTheme.ToColor(row.Highlight ? ChromeColors.Loss : ChromeColors.Divider), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 10f, ContentMarginBottom = 10f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        card.AddThemeStyleboxOverride("panel", box);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", 8);
        var badge = new SeatBadge();
        badge.Show(row.Seat);
        head.AddChild(badge);
        var name = new Label { Text = row.Name, SizeFlagsHorizontal = SizeFlags.ExpandFill, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        name.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        head.AddChild(name);
        foreach (string text in row.Badges)
        {
            head.AddChild(Pill(text));
        }

        if (row.Right is { } right)
        {
            var side = new Label { Text = right };
            side.AddThemeFontSizeOverride("font_size", 13);
            side.AddThemeColorOverride("font_color", ChromeTheme.ToColor(row.Highlight ? ChromeColors.ErrorText : ChromeColors.MutedText));
            head.AddChild(side);
        }

        column.AddChild(head);
        column.AddChild(NetworkLobbyRows.Small(row.Detail, ChromeColors.MutedText));
        var actions = new HFlowContainer();
        actions.AddThemeConstantOverride("h_separation", 8);
        actions.AddThemeConstantOverride("v_separation", 6);
        int seat = row.Seat;
        if (question)
        {
            actions.AddChild(Make("Answer…", true, () => AnswerPressed?.Invoke(seat)));
        }

        if (row.Actions.ShowWaitSwitch)
        {
            bool on = row.Actions.WaitOn;
            Button wait = Make(on ? MatchBanners.StopWaitingLabel : PlayersTabModel.WaitLabel, true, () => WaitToggled?.Invoke(seat, !on));
            wait.SetTip(on ? "Let the turn go on without this player." : "Pause the turn until this player comes back.");
            actions.AddChild(wait);
        }

        if (row.Actions.CanRelease)
        {
            actions.AddChild(Make("Release seat", true, () => ReleasePressed?.Invoke(seat)));
        }

        if (row.Actions.CanHandToAi)
        {
            actions.AddChild(Make(HandToAiText.Label, true, () => HandToAiPressed?.Invoke(seat)));
        }

        if (row.Actions.CanRemove)
        {
            actions.AddChild(Make("Remove player", true, () => RemovePressed?.Invoke(seat)));
        }

        if (actions.GetChildCount() > 0)
        {
            column.AddChild(actions);
        }

        card.AddChild(column);
        return card;
    }

    private static Label Pill(string text)
    {
        var pill = new Label { Text = text };
        pill.AddThemeFontSizeOverride("font_size", 11);
        pill.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(10);
        pill.AddThemeStyleboxOverride("normal", box);
        return pill;
    }

    private static Button Make(string text, bool enabled, Action pressed)
    {
        var button = new Button { Text = text, Disabled = !enabled, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 30f) };
        button.AddThemeFontSizeOverride("font_size", 13);
        button.Pressed += pressed;
        return button;
    }

    private static void Clear(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Words how many players there are, for the console's header.</summary>
    /// <remarks>
    /// <para>Purpose: The header's subtitle counts the people in the match.</para>
    /// <para>When to use: When the console draws its header.</para>
    /// <para>Expected outcome: For example "2 players".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The tab.</param>
    public static string Subtitle(PlayersTabView view)
    {
        int humans = view.Rows.Count(row => !row.Badges.Contains("AI", StringComparer.Ordinal));
        return string.Create(CultureInfo.InvariantCulture, $"{humans} {Counted.Word(humans, "player", "players")}");
    }
}
