using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The left column of the multiplayer lobby: the map, the forces and the game options.</summary>
/// <remarks>
/// <para>Purpose: Shows the map with its Global and Regional choice, the forces (game size, starting month, unit caps and costs) and the game options with the rows for several humans. The host player edits them with the solo screen's own parts (<see cref="LobbyMapTabs"/>, <see cref="LobbyForces"/>, the Game Options pop-over and the commander pop-over) and a guest reads the same values as text.</para>
/// <para>When to use: Built once by <see cref="NetworkLobbyScreen"/>, which hands it each lobby state.</para>
/// <para>Expected outcome: Raises one event for each change. Nothing here sends it. The content is rebuilt only when what it shows changed, so an open drop-down is not closed by a chat line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "The nodes belong to the scene tree, which frees them with the screen.")]
internal sealed class NetworkSetupColumn
{
    /// <summary>The card.</summary>
    private readonly NetworkCard _card = new(string.Empty, "SetupCard");

    /// <summary>The box that holds the content.</summary>
    private readonly VBoxContainer _content = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

    /// <summary>Forgets the choices of a lobby that was left.</summary>
    /// <remarks>
    /// <para>Purpose: The next lobby must not start with the commanders and options of the one before.</para>
    /// <para>When to use: When the lobby is left or replaced by a saved match.</para>
    /// <para>Expected outcome: The next state builds the choices anew.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Forget()
    {
        Model = null;
        _signature = string.Empty;
    }

    /// <summary>What the content was last built from.</summary>
    private string _signature = string.Empty;

    /// <summary>The region that the Regional tab shows.</summary>
    private string? _regionId;

    /// <summary>Raised when the host player picks another map.</summary>
    /// <remarks>
    /// <para>Purpose: A map change is a request to the host.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the map's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? MapPicked;

    /// <summary>Raised when the host player changes a game option or the forces.</summary>
    /// <remarks>
    /// <para>Purpose: The options go to the host as one request.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the whole set of options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyOptions>? SetupChanged;

    /// <summary>Raised when the host player picks a choice of an option for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: Each such option is a drop-down, and <see cref="HostOptionCycle"/> works out the new settings.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the row's key and the index of the choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string, int>? OptionPicked;

    /// <summary>Raised when the host player flips a check box of an option for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: The two on-or-off options are check boxes.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the row's key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? OptionToggled;

    /// <summary>Raised when the host player changes a commander (a seat's or the stand-in's).</summary>
    /// <remarks>
    /// <para>Purpose: The host's own computer keeps the keys, and the model of an AI seat goes to the lobby so that everyone reads it.</para>
    /// <para>When to use: Subscribe once, in the host's role.</para>
    /// <para>Expected outcome: Carries the model after the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<LobbyModel>? CommandersChanged;

    /// <summary>The solo screen's model of this lobby, for the host player, or null for a guest.</summary>
    /// <remarks>
    /// <para>Purpose: The parts that are reused read it, and the commander choices live in it.</para>
    /// <para>When to use: By the host's driver, to read the commanders when the match starts.</para>
    /// <para>Expected outcome: Updated by <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyModel? Model { get; private set; }

    /// <summary>The Game Options pop-over and what opens it.</summary>
    /// <remarks>
    /// <para>Purpose: The same panel as the new-game screen's, so the screen must add its pop-over to the tree.</para>
    /// <para>When to use: By the screen.</para>
    /// <para>Expected outcome: Edits go to <see cref="SetupChanged"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyOptionsHost Options { get; }

    /// <summary>The commander pop-over and its buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Key, model, effort, sort and doctrine of an AI seat and of the stand-in, as on the new-game screen.</para>
    /// <para>When to use: By the screen and the host's driver.</para>
    /// <para>Expected outcome: Changes update <see cref="Model"/> and raise <see cref="CommandersChanged"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbyCommanders Commanders { get; }

    /// <summary>The card to place in the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The screen adds it to its columns.</para>
    /// <para>When to use: When the screen is built.</para>
    /// <para>Expected outcome: The card with its content.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control Root => _card;

    /// <summary>Builds the column.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the scroll that holds the content and the reused parts.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: A card that waits for <see cref="Show"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public NetworkSetupColumn()
    {
        var scroll = new ScrollContainer { Name = "SetupScroll", SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _content.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(_content);
        _card.Body.AddChild(scroll);
        Options = new LobbyOptionsHost(() => Model, UseOptions);
        Commanders = new LobbyCommanders(() => Model, UseCommanders);
    }

    /// <summary>Shows a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Brings the shadow model up to the lobby and rebuilds the content when it changed.</para>
    /// <para>When to use: After each lobby message.</para>
    /// <para>Expected outcome: The host player gets the solo screen's controls, and a guest gets text. A map that is not installed here shows its name only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the model made.</param>
    /// <param name="input">The lobby.</param>
    /// <param name="maps">The maps installed on this computer.</param>
    /// <param name="map">The lobby's map when it is installed here.</param>
    public void Show(HostLobbyView view, LobbyInput input, ImmutableArray<MapSummary> maps, MapSummary? map)
    {
        bool host = view.Controls.CanEditSeats;
        Model = host ? NetworkShadow.Sync(Model, input, maps, map) : null;
        if (Model is { } model)
        {
            Commanders.Follow(model);
            Options.Follow(model);
        }

        string signature = string.Join('|', input.MapName, input.Settings, view.Controls, map?.Id, host, input.Loaded, Model?.Commanders.Length, StandInText());
        if (string.Equals(signature, _signature, StringComparison.Ordinal))
        {
            return;
        }

        _signature = signature;
        Rebuild(view, input, map);
    }

    /// <summary>Describes the stand-in's choice so that its button is rebuilt when it changes.</summary>
    /// <remarks>
    /// <para>Purpose: The content is rebuilt only on a change, and the stand-in's button text is part of it.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A string that differs when the stand-in's model, effort or doctrine does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private string StandInText() => Model is { } model ? model.CommanderAt(NetworkShadow.StandInRow(model)).ToString() : string.Empty;

    /// <summary>Takes what the options pop-over changed.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the model and sends the options to the host.</para>
    /// <para>When to use: When the pop-over changes an option.</para>
    /// <para>Expected outcome: Raises <see cref="SetupChanged"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model with the new options.</param>
    private void UseOptions(LobbyModel model)
    {
        Model = model;
        SetupChanged?.Invoke(model.Options);
    }

    /// <summary>Takes what the commander pop-over changed.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the model and tells the driver.</para>
    /// <para>When to use: When the pop-over changes a choice or its models arrive.</para>
    /// <para>Expected outcome: Raises <see cref="CommandersChanged"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model with the new choices.</param>
    private void UseCommanders(LobbyModel model)
    {
        Model = model;
        CommandersChanged?.Invoke(model);
    }

    /// <summary>Rebuilds the content.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the map, the forces, the game options and the options for several humans.</para>
    /// <para>When to use: When what the column shows changed.</para>
    /// <para>Expected outcome: The old content is freed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="input">The lobby.</param>
    /// <param name="map">The lobby's map when it is installed here.</param>
    private void Rebuild(HostLobbyView view, LobbyInput input, MapSummary? map)
    {
        foreach (Node child in _content.GetChildren())
        {
            _content.RemoveChild(child);
            child.QueueFree();
        }

        LobbyModel? model = Model;
        bool edits = view.Controls.CanChangeMap && model?.Map is not null;
        if (edits)
        {
            _regionId = LobbyMapTabs.Add(_content, model!, _regionId, chosen => MapPicked?.Invoke(chosen.Map!.Id));
        }
        else
        {
            _content.AddChild(TextRow("Map", input.MapName));
        }

        string sides = input.MaxSides > 0 ? $"Up to {input.MaxSides} sides" : "This map is not installed on this computer";
        _content.AddChild(NetworkLobbyRows.Small(sides, ChromeColors.MutedText));
        _content.AddChild(Space(8f));
        Button? opener = null;
        if (view.Controls.CanChangeOptions && model is not null)
        {
            VBoxContainer forces = LobbyForces.Build(model, options => SetupChanged?.Invoke(options), Options.Toggle);
            opener = forces.FindChild("GameOptionsButton", true, false) as Button;
            opener?.GetParent().RemoveChild(opener);
            _content.AddChild(forces);
        }
        else
        {
            _content.AddChild(Caps("Forces"));
            foreach (HostLobbySetupRow row in view.ForcesRows.IsDefault ? [] : view.ForcesRows)
            {
                _content.AddChild(TextRow(row.Label, row.Value));
            }

            if (map is not null && input.Settings.Setup is { } setup)
            {
                _content.AddChild(Space(6f));
                _content.AddChild(LobbyForces.Units(ForcesSection.Of(map, setup.Size)));
            }
        }

        _content.AddChild(Space(14f));
        _content.AddChild(Caps("Game options"));
        foreach (HostLobbySetupRow row in view.GameRows.IsDefault ? [] : view.GameRows)
        {
            _content.AddChild(TextRow(row.Label, row.Value));
        }

        foreach (HostLobbyOptionRow option in view.Options)
        {
            _content.AddChild(OptionRow(option));
            if (option.Key == "PlayerDrops" && model is not null && (view.Controls.CanChangeOptions || input.Loaded) && input.Settings.PlayerDrops == AgentWars.Core.State.PlayerDrops.AskHost)
            {
                _content.AddChild(StandInRow(model));
            }
        }

        if (view.DefaultsNote is { } note)
        {
            Label label = NetworkLobbyRows.Small(note, ChromeColors.MutedText);
            _content.AddChild(Space(6f));
            _content.AddChild(label);
        }

        if (opener is not null)
        {
            opener.Text = "Edit game options";
            opener.CustomMinimumSize = new Vector2(0f, 38f);
            _content.AddChild(Space(8f));
            _content.AddChild(opener);
        }
    }

    /// <summary>Makes the row of the stand-in commander.</summary>
    /// <remarks>
    /// <para>Purpose: When a dropped player's side asks the host, the host player sets up who plays it, with the commander pop-over. Only this computer holds its key.</para>
    /// <para>When to use: Under Player drops, when it is Pause and ask the host.</para>
    /// <para>Expected outcome: A label and the commander button of the extra row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The shadow model.</param>
    private VBoxContainer StandInRow(LobbyModel model)
    {
        Button button = Commanders.ButtonFor(model, NetworkShadow.StandInRow(model));
        button.Name = "StandInCommander";
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return Row("Stand-in commander", button, false, "Plays the side of a player who dropped, when you let it. Its key stays on this computer.");
    }

    /// <summary>Makes the row of an option for several humans.</summary>
    /// <remarks>
    /// <para>Purpose: A drop-down or a check box for the host player, and the value as text for a guest.</para>
    /// <para>When to use: For each option row of the view.</para>
    /// <para>Expected outcome: The row's label with its NEW tag, and the control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="option">The row.</param>
    private VBoxContainer OptionRow(HostLobbyOptionRow option)
    {
        if (!option.Editable)
        {
            return Row(option.Label, ValueLabel(option.Value), option.IsNew, option.Tip);
        }

        if (option.Choices.IsDefaultOrEmpty)
        {
            var box = new CheckBox { Text = string.Empty, ButtonPressed = string.Equals(option.Value, "On", StringComparison.Ordinal), Name = "Toggle" + option.Key, SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd, TooltipText = option.Tip };
            box.Toggled += _ => OptionToggled?.Invoke(option.Key);
            return Row(option.Label, box, option.IsNew, option.Tip);
        }

        var pick = new OptionButton { Name = "Pick" + option.Key, FitToLongestItem = false, ClipText = true, CustomMinimumSize = new Vector2(150f, 0f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = option.Tip };
        foreach (string choice in option.Choices)
        {
            pick.AddItem(choice);
        }

        pick.Select(option.Selected);
        pick.ItemSelected += index => OptionPicked?.Invoke(option.Key, (int)index);
        return Row(option.Label, pick, option.IsNew, option.Tip);
    }

    /// <summary>Makes a label and value row.</summary>
    /// <remarks>
    /// <para>Purpose: A read-only line of the column.</para>
    /// <para>When to use: For forces and game options that this player cannot edit here.</para>
    /// <para>Expected outcome: The label at the left and the value at the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="value">The value.</param>
    private static VBoxContainer TextRow(string label, string value) => Row(label, ValueLabel(value), false, string.Empty);

    /// <summary>Makes the right-aligned value label.</summary>
    /// <remarks>
    /// <para>Purpose: Values are plain text on the right of a row.</para>
    /// <para>When to use: For a read-only value.</para>
    /// <para>Expected outcome: A label that wraps when it is long.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The value.</param>
    private static Label ValueLabel(string value) => new() { Text = value, HorizontalAlignment = HorizontalAlignment.Right, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(90f, 0f), VerticalAlignment = VerticalAlignment.Center };

    /// <summary>Makes one row of the column: a label with an optional NEW tag, and a control.</summary>
    /// <remarks>
    /// <para>Purpose: All rows share one shape and a rule under them.</para>
    /// <para>When to use: By the row builders.</para>
    /// <para>Expected outcome: The row with a thin rule below it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="value">The control that holds the value.</param>
    /// <param name="isNew">Whether to tag the label NEW.</param>
    /// <param name="tip">The tip, or empty.</param>
    private static VBoxContainer Row(string label, Control value, bool isNew, string tip)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        var line = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 36f) };
        line.AddThemeConstantOverride("separation", 8);
        var name = new Label { Text = label, VerticalAlignment = VerticalAlignment.Center, TooltipText = tip };
        name.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        line.AddChild(name);
        if (isNew)
        {
            line.AddChild(NetworkFields.NewTag());
        }

        value.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        line.AddChild(value);
        box.AddChild(line);
        box.AddChild(LobbyParts.Rule());
        return box;
    }

    /// <summary>Makes a small capital heading.</summary>
    /// <remarks>
    /// <para>Purpose: Forces and Game options head their parts.</para>
    /// <para>When to use: Above a part.</para>
    /// <para>Expected outcome: A heading with a little room under it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static VBoxContainer Caps(string text)
    {
        var box = new VBoxContainer();
        box.AddChild(NetworkFields.Caps(text));
        box.AddChild(Space(4f));
        return box;
    }

    /// <summary>Makes a gap.</summary>
    /// <remarks>
    /// <para>Purpose: Vertical room between parts.</para>
    /// <para>When to use: Between parts.</para>
    /// <para>Expected outcome: An empty control of that height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="height">The height in pixels.</param>
    private static Control Space(float height) => new() { CustomMinimumSize = new Vector2(0f, height) };
}
