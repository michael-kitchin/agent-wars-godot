using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The host player's own controls above the seats of the multiplayer lobby.</summary>
/// <remarks>
/// <para>Purpose: Holds the map choice, Open to players with its dialog, and Load saved match, so that <see cref="NetworkLobbyScreen"/> holds nothing that only the host uses. A control shows only when <see cref="LobbyRoleControls"/> allows it for this player.</para>
/// <para>When to use: Built once by the flow that hosts, and updated after each lobby state.</para>
/// <para>Expected outcome: Raises its events for each press. It changes nothing by itself.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class HostLobbyBar : Node
{
    /// <summary>The drop-down of the installed maps.</summary>
    private readonly OptionButton _map = new() { Name = "MapChoice", CustomMinimumSize = new Vector2(280f, 0f), FitToLongestItem = false, ClipText = true };

    /// <summary>Opens the dialog of the door.</summary>
    private readonly Button _door = new() { Name = "OpenToPlayers" };

    /// <summary>Asks for a saved match.</summary>
    private readonly Button _load = new() { Text = "Load saved match", Name = "LoadSaved" };

    /// <summary>The box that holds the three controls.</summary>
    private readonly HBoxContainer _line = new() { Name = "HostBar" };

    /// <summary>The maps that the drop-down shows now, so that a redraw does not rebuild it for nothing.</summary>
    private ImmutableArray<MapSummary> _shown = [];

    /// <summary>Whether an item of the drop-down is being set by the code and not by the player.</summary>
    private bool _setting;

    /// <summary>The dialog of the door.</summary>
    public OpenToPlayersDialog Dialog { get; } = new();

    /// <summary>Raised when the player picks another map.</summary>
    /// <remarks>
    /// <para>Purpose: A map change is a request to the host.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised with the map's ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? MapPicked;

    /// <summary>Raised when the player asks to load a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: The flow opens the file dialog.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LoadRequested;

    /// <summary>Puts the controls on a lobby screen.</summary>
    /// <remarks>
    /// <para>Purpose: The bar lives in the screen's host slot and the dialog over the screen.</para>
    /// <para>When to use: Once, before the first lobby state.</para>
    /// <para>Expected outcome: The bar is hidden until <see cref="Update"/> shows something.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="screen">The lobby screen.</param>
    public void Attach(NetworkLobbyScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        _line.AddThemeConstantOverride("separation", 8);
        _line.AddChild(_map);
        _line.AddChild(_door);
        _line.AddChild(_load);
        _line.Visible = false;
        screen.HostSlot.AddChild(_line);
        screen.AddChild(this);
        screen.AddChild(Dialog);
        _map.ItemSelected += index =>
        {
            if (!_setting && index >= 0 && index < _shown.Length)
            {
                MapPicked?.Invoke(_shown[(int)index].Id);
            }
        };
        _door.Pressed += Dialog.Open;
        _load.Pressed += () => LoadRequested?.Invoke();
    }

    /// <summary>Shows what this player may do.</summary>
    /// <remarks>
    /// <para>Purpose: Each control follows its flag, and the map drop-down shows the lobby's map.</para>
    /// <para>When to use: After each lobby state.</para>
    /// <para>Expected outcome: The bar shows when any flag is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="controls">What this player may do.</param>
    /// <param name="input">The lobby.</param>
    /// <param name="maps">The maps installed here.</param>
    /// <param name="mapId">The ID of the lobby's map.</param>
    public void Update(LobbyRoleControls controls, ImmutableArray<MapSummary> maps, string mapId)
    {
        ArgumentNullException.ThrowIfNull(controls);
        _line.Visible = controls.CanChangeMap || controls.CanOpenDoor || controls.CanLoad;
        _map.Visible = controls.CanChangeMap;
        _door.Visible = controls.CanOpenDoor;
        _load.Visible = controls.CanLoad;
        _door.Text = OpenToPlayersModel.OpenLabel + "…";
        if (!_shown.SequenceEqual(maps))
        {
            _setting = true;
            _map.Clear();
            foreach (MapSummary map in maps)
            {
                _map.AddItem(map.DisplayName);
            }

            _shown = maps;
            _setting = false;
        }

        int selected = _shown.ToList().FindIndex(map => string.Equals(map.Id, mapId, StringComparison.Ordinal));
        if (selected >= 0 && _map.Selected != selected)
        {
            _setting = true;
            _map.Select(selected);
            _setting = false;
        }
    }
}
