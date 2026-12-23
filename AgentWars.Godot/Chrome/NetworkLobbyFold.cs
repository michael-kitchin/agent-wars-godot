using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Folds the lobby's side columns into panels when the window is too narrow for them.</summary>
/// <remarks>
/// <para>Purpose: <see cref="NetworkLobbyColumns"/> says which columns stand in the row. A column that does not is moved into a panel over the seat table, which a button in the lobby's bar opens and closes, so that nothing runs past the window's right edge.</para>
/// <para>When to use: By <see cref="NetworkLobbyScreen"/>, built once and applied each time the screen's size changes.</para>
/// <para>Expected outcome: A standing column sits in its place in the row; a folded one opens from its button, one panel at a time. Chat lines that arrive while the chat is folded and closed mark its button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class NetworkLobbyFold
{
    /// <summary>The words of the button that opens the settings column.</summary>
    public const string SetupLabel = "Game setup";

    /// <summary>The node name of the button that opens the settings column, which the launch panel tool presses.</summary>
    public const string SetupButtonName = "SetupButton";

    /// <summary>The words of the button that opens the invitation and chat column.</summary>
    public const string InviteLabel = "Invite & chat";

    /// <summary>The mark that follows the invitation button's words while chat lines are unread.</summary>
    public const string UnreadMark = " •";

    /// <summary>The row of the three columns.</summary>
    private readonly HBoxContainer _row;

    /// <summary>The settings column's root.</summary>
    private readonly Control _left;

    /// <summary>The invitation and chat column's root.</summary>
    private readonly Control _right;

    /// <summary>The panel that holds the settings column while it is folded.</summary>
    private readonly PanelContainer _leftPanel = Drawer("SetupDrawer");

    /// <summary>The panel that holds the invitation and chat column while it is folded.</summary>
    private readonly PanelContainer _rightPanel = Drawer("InviteDrawer");

    /// <summary>The bar's button that opens the settings column.</summary>
    private readonly Button _leftButton = BarButton(SetupLabel, SetupButtonName);

    /// <summary>The bar's button that opens the invitation and chat column.</summary>
    private readonly Button _rightButton = BarButton(InviteLabel, "InviteButton");

    /// <summary>The chat lines that the player has seen.</summary>
    private int _seenChat;

    /// <summary>The chat lines that the lobby holds.</summary>
    private int _chat;

    /// <summary>The last widths applied.</summary>
    private NetworkLobbyColumns? _widths;

    /// <summary>Builds the panels and the bar's buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the two buttons before the role words in the bar, and the two panels above the row of columns.</para>
    /// <para>When to use: Once, after the bar and the row are in the screen.</para>
    /// <para>Expected outcome: Hidden panels and buttons until <see cref="Apply"/> folds a column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The lobby screen.</param>
    /// <param name="row">The row of the three columns, already in the screen.</param>
    /// <param name="left">The settings column's root, the row's first child.</param>
    /// <param name="right">The invitation and chat column's root, the row's last child.</param>
    /// <param name="role">The role words in the bar, which the buttons go before.</param>
    public NetworkLobbyFold(Control screen, HBoxContainer row, Control left, Control right, Control role)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(role);
        _row = row;
        _left = left;
        _right = right;
        Node bar = role.GetParent();
        bar.AddChild(_leftButton);
        bar.AddChild(_rightButton);
        bar.MoveChild(_leftButton, role.GetIndex());
        bar.MoveChild(_rightButton, role.GetIndex());
        _leftButton.Toggled += open => Open(_leftPanel, open);
        _rightButton.Toggled += open => Open(_rightPanel, open);
        screen.AddChild(_leftPanel);
        screen.AddChild(_rightPanel);
    }

    /// <summary>Docks or folds the side columns for the window's widths.</summary>
    /// <remarks>
    /// <para>Purpose: Follows <see cref="NetworkLobbyColumns.ShowsLeft"/> and <see cref="NetworkLobbyColumns.ShowsRight"/>.</para>
    /// <para>When to use: Each time the screen arranges its columns.</para>
    /// <para>Expected outcome: Each column sits in the row or in its panel, the panels lie over the seat table from the left and the right, and a column that stands again closes its panel and hides its button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="widths">The widths for the window.</param>
    /// <param name="top">The top of the row, from the screen's top.</param>
    /// <param name="bottom">The bottom of the row, as an offset from the screen's bottom.</param>
    public void Apply(NetworkLobbyColumns widths, float top, float bottom)
    {
        ArgumentNullException.ThrowIfNull(widths);
        _widths = widths;
        Place(_left, _leftPanel, _leftButton, widths.ShowsLeft, 0);
        Place(_right, _rightPanel, _rightButton, widths.ShowsRight, -1);
        float gap = NetworkLobbyColumns.Gap;
        _leftPanel.SetAnchorsPreset(Control.LayoutPreset.LeftWide);
        _leftPanel.OffsetLeft = gap;
        _leftPanel.OffsetRight = gap + widths.Left;
        _rightPanel.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        _rightPanel.OffsetLeft = -(gap + widths.Right);
        _rightPanel.OffsetRight = -gap;
        foreach (PanelContainer panel in new[] { _leftPanel, _rightPanel })
        {
            panel.OffsetTop = top;
            panel.OffsetBottom = bottom;
        }

        ShowUnread();
    }

    /// <summary>Counts the lobby's chat lines, so that lines the player has not seen mark the button.</summary>
    /// <remarks>
    /// <para>Purpose: A folded chat must not hide a new line.</para>
    /// <para>When to use: Each time the lobby is shown.</para>
    /// <para>Expected outcome: The button carries the mark while the chat is folded and closed and has lines the player has not seen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The number of chat lines.</param>
    public void CountChat(int lines)
    {
        _chat = lines;
        if (_widths?.ShowsRight != false || _rightPanel.Visible)
        {
            _seenChat = lines;
        }

        ShowUnread();
    }

    /// <summary>Moves a column into the row or into its panel.</summary>
    /// <param name="column">The column's root.</param>
    /// <param name="panel">The column's panel.</param>
    /// <param name="button">The column's button in the bar.</param>
    /// <param name="stands">Whether the column stands in the row.</param>
    /// <param name="index">Its place in the row: 0 for the first, -1 for the last.</param>
    private void Place(Control column, PanelContainer panel, Button button, bool stands, int index)
    {
        Node home = stands ? _row : panel;
        if (column.GetParent() != home)
        {
            column.GetParent()?.RemoveChild(column);
            home.AddChild(column);
            if (stands)
            {
                _row.MoveChild(column, index < 0 ? _row.GetChildCount() - 1 : index);
            }
        }

        button.Visible = !stands;
        if (stands)
        {
            button.SetPressedNoSignal(false);
            panel.Visible = false;
        }
    }

    /// <summary>Opens or closes a panel, and closes the other.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="open">Whether to open it.</param>
    private void Open(PanelContainer panel, bool open)
    {
        panel.Visible = open;
        PanelContainer other = panel == _leftPanel ? _rightPanel : _leftPanel;
        Button otherButton = panel == _leftPanel ? _rightButton : _leftButton;
        if (open && other.Visible)
        {
            other.Visible = false;
            otherButton.SetPressedNoSignal(false);
        }

        if (panel == _rightPanel && open)
        {
            _seenChat = _chat;
        }

        ShowUnread();
    }

    /// <summary>Marks the invitation button while chat lines are unread.</summary>
    private void ShowUnread() => _rightButton.Text = InviteLabel + (_chat > _seenChat ? UnreadMark : string.Empty);

    /// <summary>Makes a hidden panel with the bar's ground, for a folded column.</summary>
    /// <param name="name">The node's name.</param>
    private static PanelContainer Drawer(string name)
    {
        var panel = new PanelContainer { Name = name, Visible = false };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Bar) });
        return panel;
    }

    /// <summary>Makes a hidden toggle button for the bar.</summary>
    /// <param name="text">The button's words.</param>
    /// <param name="name">The node's name.</param>
    private static Button BarButton(string text, string name) =>
        new() { Text = text, Name = name, ToggleMode = true, Visible = false, FocusMode = Control.FocusModeEnum.None, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
}
