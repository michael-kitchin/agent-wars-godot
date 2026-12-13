using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The console that docks on the right.</summary>
/// <remarks>
/// <para>Purpose: A rail of tab buttons with a panel beside it. It starts folded. Only the Orders tab works, and only when this client is not observing; the others are shown disabled. Which tab opens and when it folds is decided by <see cref="ConsoleState"/>.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when the view changes.</para>
/// <para>Expected outcome: The panel shows how many orders are queued and what the commanders are doing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ConsoleFrame : HBoxContainer
{
    /// <summary>The state.</summary>
    private ConsoleState _state = ConsoleState.Start;

    /// <summary>Whether this client observes.</summary>
    private bool _observing;

    /// <summary>The panel beside the rail.</summary>
    private readonly PanelContainer _panel = new() { CustomMinimumSize = new Vector2(300f, 0f), Visible = false };

    /// <summary>The panel's title.</summary>
    private readonly Label _title = new();

    /// <summary>The panel's first line.</summary>
    private readonly Label _subtitle = new();

    /// <summary>The panel's commander line.</summary>
    private readonly Label _commanders = new();

    /// <summary>The rail's buttons.</summary>
    private readonly VBoxContainer _rail = new();

    /// <summary>The list of queued orders.</summary>
    private readonly OrdersTab _orders = new() { Name = "OrdersTab" };

    /// <summary>Docks the console and builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Anchors to the right edge below the top bar and stops mouse input, so a click on it never reaches the map.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A folded rail.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        OffsetTop = 72f;
        GrowHorizontal = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Ignore;
        var content = new VBoxContainer();
        content.AddChild(_title);
        content.AddChild(_subtitle);
        content.AddChild(_commanders);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, CustomMinimumSize = new Vector2(0f, 260f), SizeFlagsVertical = SizeFlags.ExpandFill };
        _orders.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(_orders);
        content.AddChild(scroll);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_top", 12);
        margin.AddChild(content);
        _panel.AddChild(margin);
        AddChild(_panel);
        var rail = new PanelContainer();
        rail.AddChild(_rail);
        AddChild(rail);
        foreach (ConsoleTab tab in Enum.GetValues<ConsoleTab>())
        {
            var button = new Button { Text = tab.ToString(), CustomMinimumSize = new Vector2(88f, 0f), Name = tab.ToString() };
            button.Pressed += () =>
            {
                _state = _state.Click(tab, _observing);
                Refresh();
            };
            _rail.AddChild(button);
        }

        Refresh();
    }

    /// <summary>The list of queued orders.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome fills it and listens to its presses.</para>
    /// <para>When to use: Read once after the frame is built.</para>
    /// <para>Expected outcome: The Orders tab's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrdersTab Orders => _orders;

    /// <summary>Shows what a view says.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the texts of the Orders tab and which tabs are enabled.</para>
    /// <para>When to use: When a view or a seat's status arrives.</para>
    /// <para>Expected outcome: The panel shows the queued count and the commanders' status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether this client observes.</param>
    /// <param name="queued">How many orders are queued.</param>
    /// <param name="turn">The turn number.</param>
    /// <param name="ready">How many commanders are ready.</param>
    /// <param name="active">How many commanders are active.</param>
    public void Show(bool observing, int queued, int turn, int ready, int active)
    {
        _observing = observing;
        _title.Text = "Orders";
        _subtitle.Text = ConsoleState.OrdersSubtitle(queued, turn);
        _commanders.Text = ConsoleState.CommanderStatus(ready, active, observing);
        Refresh();
    }

    /// <summary>Applies the state to the controls.</summary>
    /// <remarks>
    /// <para>Purpose: Shows or hides the panel and enables or disables the tabs.</para>
    /// <para>When to use: After a click or a view.</para>
    /// <para>Expected outcome: The controls match the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Refresh()
    {
        _panel.Visible = !_state.IsFolded;
        foreach (Node child in _rail.GetChildren())
        {
            if (child is Button button && Enum.TryParse(button.Name.ToString(), out ConsoleTab tab))
            {
                button.Disabled = !ConsoleState.IsEnabled(tab, _observing);
                button.ButtonPressed = !_state.IsFolded && _state.Selected == tab;
                button.ToggleMode = true;
            }
        }
    }
}
