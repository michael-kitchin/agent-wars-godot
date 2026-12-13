using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="LobbyModel"/>: the map, a row for each side with its numbered flag, Human or AI and home, Add and Remove side, Observe only, the caption and Start. It holds no rule; every choice goes through the model and the screen draws the model that comes back. Nothing for chat, invitations or options that are not built is offered.</para>
/// <para>When to use: Add it to the interface, call <see cref="Show"/> when the installed maps are known, and listen to <see cref="StartRequested"/>.</para>
/// <para>Expected outcome: Enter or Start raises the event with the chosen model when every row has a home.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LobbyScreen : Control
{
    /// <summary>The model on screen.</summary>
    private LobbyModel? _model;

    /// <summary>The box that holds the screen's controls.</summary>
    private readonly VBoxContainer _content = new();

    /// <summary>Raised when the player starts a match.</summary>
    /// <remarks>
    /// <para>Purpose: The game client loads the map and starts the match.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the model whose <see cref="LobbyModel.CanStart"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyModel>? StartRequested;

    /// <summary>Builds the frame and shows that the maps are being read.</summary>
    /// <remarks>
    /// <para>Purpose: Centers a panel and shows one line until <see cref="Show"/> is called.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A panel with a title.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var backdrop = new ColorRect { Color = ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.Bar) };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(backdrop);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(432f, 0f), Position = new Vector2(12f, 12f) };
        AddChild(panel);
        var margin = new MarginContainer();
        foreach (string side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", 20);
        }

        panel.AddChild(margin);
        _content.AddThemeConstantOverride("separation", 12);
        margin.AddChild(_content);
        Render();
    }

    /// <summary>Starts a match when Enter is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Enter starts when Start is enabled, and Escape does nothing.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: <see cref="StartRequested"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter } && _model is { CanStart: true } model)
        {
            GetViewport().SetInputAsHandled();
            StartRequested?.Invoke(model);
        }
    }

    /// <summary>Shows the screen with the installed maps.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a model from the maps and the launch choices and draws it.</para>
    /// <para>When to use: When the worker has read the summaries, and again after a cancelled load.</para>
    /// <para>Expected outcome: The map list and rows, or one sentence when no map is installed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The summaries of the installed maps.</param>
    /// <param name="sides">The number of sides to start with.</param>
    /// <param name="observe">Whether Observe only starts ticked.</param>
    public void Show(ImmutableArray<MapSummary> maps, int sides, bool observe)
    {
        LobbyModel model = LobbyModel.Create(maps);
        while (model.Map is not null && model.Rows.Length < sides && model.Rows.Length < model.Map.MaxSides)
        {
            model = model.AddSide();
        }

        Use(observe ? model.WithObserveOnly(true) : model);
    }

    /// <summary>Shows a model that the screen had before, with its choices kept.</summary>
    /// <remarks>
    /// <para>Purpose: A cancelled load returns to the screen as the player left it.</para>
    /// <para>When to use: After Cancel or a failed load.</para>
    /// <para>Expected outcome: The same rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Use(LobbyModel model)
    {
        _model = model;
        Render();
    }

    /// <summary>Draws the model.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the controls from the model, so the screen can never disagree with it.</para>
    /// <para>When to use: After every choice.</para>
    /// <para>Expected outcome: Controls for the current model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Render()
    {
        foreach (Node child in _content.GetChildren())
        {
            _content.RemoveChild(child);
            child.QueueFree();
        }

        _content.AddChild(new Label { Text = "New game", CustomMinimumSize = new Vector2(0f, 30f), VerticalAlignment = VerticalAlignment.Center });
        if (_model is null)
        {
            _content.AddChild(new Label { Text = "Looking for maps." });
            return;
        }

        if (_model.Map is null)
        {
            _content.AddChild(new Label { Text = LobbyModel.NoMapsText });
            return;
        }

        AddMapRow(_model);
        foreach ((LobbyRow row, int index) in _model.Rows.Select((row, index) => (row, index)))
        {
            AddSideRow(_model, row, index);
        }

        var sides = new HBoxContainer();
        sides.AddThemeConstantOverride("separation", 8);
        sides.AddChild(Action("Add another opponent", _model.Rows.Length < _model.Map.MaxSides, () => Use(_model.AddSide())));
        sides.AddChild(Action("Remove opponent", _model.Rows.Length > LobbyModel.MinSides, () => Use(_model.RemoveSide())));
        _content.AddChild(sides);
        var observe = new CheckBox { Text = "Observe only", ButtonPressed = _model.ObserveOnly };
        observe.Toggled += pressed => Use(_model.WithObserveOnly(pressed));
        _content.AddChild(observe);
        _content.AddChild(new Label { Text = _model.Caption });
        var start = Action("Start game", _model.CanStart, () => StartRequested?.Invoke(_model));
        start.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        start.CustomMinimumSize = new Vector2(0f, 42f);
        _content.AddChild(start);
    }

    /// <summary>Adds the row that picks the map.</summary>
    /// <remarks>
    /// <para>Purpose: A dropdown of the installed maps.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: Choosing a map asks the model to change it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    private void AddMapRow(LobbyModel model)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(new Label { Text = "Map", CustomMinimumSize = new Vector2(60f, 0f) });
        var picker = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        for (int index = 0; index < model.Maps.Length; index++)
        {
            picker.AddItem(model.Maps[index].DisplayName, index);
            if (string.Equals(model.Maps[index].Id, model.Map!.Id, StringComparison.Ordinal))
            {
                picker.Selected = index;
            }
        }

        picker.ItemSelected += index => Use(model.ChooseMap(model.Maps[(int)index].Id));
        row.AddChild(picker);
        _content.AddChild(row);
    }

    /// <summary>Adds the row of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The seat's flag, Human or AI, a home dropdown and a randomize button.</para>
    /// <para>When to use: By <see cref="Render"/>.</para>
    /// <para>Expected outcome: A home choice that the model accepts or ignores.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="row">The row.</param>
    /// <param name="index">The row's index.</param>
    private void AddSideRow(LobbyModel model, LobbyRow row, int index)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 12);
        var badge = new SeatBadge();
        badge.Show(row.Number);
        line.AddChild(badge);
        line.AddChild(new Label { Text = row.Kind == SeatKind.Human ? "You" : $"Opponent {row.Number - 1}", CustomMinimumSize = new Vector2(84f, 0f) });
        var homes = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false };
        ImmutableArray<HomeSummary> free = model.FreeHomes(index);
        for (int item = 0; item < free.Length; item++)
        {
            homes.AddItem(free[item].DisplayName, item);
            if (string.Equals(free[item].Id, row.HomeId, StringComparison.Ordinal))
            {
                homes.Selected = item;
            }
        }

        homes.ItemSelected += item => Use(model.SetHome(index, free[(int)item].Id));
        line.AddChild(homes);
        line.AddChild(Action("Random", true, () => Use(model.Randomize(index, count => System.Security.Cryptography.RandomNumberGenerator.GetInt32(count)))));
        _content.AddChild(line);
    }

    /// <summary>Makes a button.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each button of the screen.</para>
    /// <para>When to use: By the methods that build rows.</para>
    /// <para>Expected outcome: A button that runs the action when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The label.</param>
    /// <param name="enabled">Whether the button works.</param>
    /// <param name="action">What it does.</param>
    private static Button Action(string text, bool enabled, Action action)
    {
        var button = new Button { Text = text, Disabled = !enabled };
        button.Pressed += action;
        return button;
    }
}
