using AgentWars.Core.Geometry;
using Godot;
using AgentWars.Core.Units;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;

namespace AgentWars.Godot.Play;

/// <summary>What the panel, the callout and the Orders tab read of a battle that the player fights.</summary>
/// <remarks>
/// <para>Purpose: Holds the battle as the rules see it, the drafts and the board, so the world's models need not know battles.</para>
/// <para>When to use: Made by the battle's order input each time something in it changes.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Planning">The battle as the rules see it.</param>
/// <param name="Drafts">The orders of the beat that are drafted.</param>
/// <param name="Board">The board of the battle on screen.</param>
/// <param name="Playing">Whether a playback, a result or a sent Ready locks new orders.</param>
internal sealed record BattleFace(BattlePlanning Planning, BattleDrafts Drafts, IUnitBoard Board, bool Playing);

/// <summary>Says which map the panels, the callout, the Orders tab and the tips belong to.</summary>
/// <remarks>
/// <para>Purpose: The panel host and the callout host subscribe to a map's input once and cannot detach. They attach to the theater once, and the theater forwards the events of the active map: the world's, or the battle's while a battle that the player fights is on screen.</para>
/// <para>When to use: One for a played match. The battle's scene enters it when its input is made and leaves it when the battle closes.</para>
/// <para>Expected outcome: Events of the inactive map are not forwarded. Leaving releases every event of the battle's input.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlayTheater : IDisposable
{
    private readonly MapInput _world;

    private MapInput? _battleInput;

    /// <summary>The input of a battle that the player watches, whose popup requests are forwarded, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A watched battle is not the active map, so its input is held apart from <see cref="_battleInput"/>.</para>
    /// <para>When to use: Set by <see cref="WatchInput"/>.</para>
    /// <para>Expected outcome: Null outside a watched battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MapInput? _watchedInput;

    /// <summary>Reads the watched battle as the popup needs it, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The popup of a watched battle lists that battle's units.</para>
    /// <para>When to use: Read by <see cref="PopupBattle"/>.</para>
    /// <para>Expected outcome: Null outside a watched battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private Func<BattleFace?>? _watchedFace;

    private Func<BattleFace?>? _face;

    /// <summary>The layer whose hex tips follow the active map, or null.</summary>
    private TooltipLayer? _tipLayer;

    /// <summary>The world's hex tips, put back when a battle closes.</summary>
    private IHexTipSource? _worldTips;

    /// <summary>The battle's hex tips while the theater is suspended.</summary>
    private IHexTipSource? _heldTips;

    /// <summary>Whether the battle is set aside.</summary>
    private bool _suspended;

    /// <summary>Gets or sets whether a live battle is set aside for playback.</summary>
    /// <remarks>
    /// <para>Purpose: The panels, popups and tips belong to the world map while playback is over a battle.</para>
    /// <para>When to use: Set by the battle screen when it suspends and resumes.</para>
    /// <para>Expected outcome: While true, no battle is the active one and the world's events are forwarded. Nothing is released, so setting false brings the battle back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Suspended
    {
        get => _suspended;
        set
        {
            if (_suspended == value)
            {
                return;
            }

            _suspended = value;
            if (_tipLayer is not null && GodotObject.IsInstanceValid(_tipLayer))
            {
                if (value)
                {
                    _heldTips = _tipLayer.Hex;
                    _tipLayer.Hex = _worldTips;
                }
                else
                {
                    _tipLayer.Hex = _heldTips;
                    _heldTips = null;
                }
            }

            CalloutCancelled?.Invoke();
            Changed?.Invoke();
        }
    }

    /// <summary>Makes the theater of a match, on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: Subscribes to the world's input for the whole match.</para>
    /// <para>When to use: When the match is built.</para>
    /// <para>Expected outcome: The world is the active map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world map's input.</param>
    public PlayTheater(MapInput world)
    {
        _world = world;
        _world.Changed += OnWorldChanged;
        _world.CalloutRequested += OnWorldCallout;
        _world.CalloutCancelled += OnWorldCancelled;
    }

    /// <summary>Raised when the active map's selection or aim changed.</summary>
    /// <remarks>
    /// <para>Purpose: Redraws the panel, the Orders tab and the callout.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each change of the active map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Changed;

    /// <summary>Raised when the active map asks for the stack callout.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the callout.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The pile, the anchor and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitPile, Vector2, bool>? CalloutRequested;

    /// <summary>Raised when the active map cancels a callout.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the callout.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each cancel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CalloutCancelled;

    /// <summary>Raised when the player chooses a cargo slot in a battle's callout.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's cargo edit goes to the battle, not to the strategic seat's edits.</para>
    /// <para>When to use: Subscribe while a battle is on screen, and release when it closes.</para>
    /// <para>Expected outcome: The row, the 1-based slot and the unit, or null to empty the slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<TransportRow, int, UnitId?>? CargoChosen;

    /// <summary>Passes a chosen cargo slot of the callout on.</summary>
    /// <remarks>
    /// <para>Purpose: The callout host cannot reach the battle's order input, so the theater carries the choice.</para>
    /// <para>When to use: By the callout host.</para>
    /// <para>Expected outcome: <see cref="CargoChosen"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The transport row.</param>
    /// <param name="slot">The 1-based slot.</param>
    /// <param name="unit">The unit, or null.</param>
    public void ChooseSlot(TransportRow row, int slot, UnitId? unit) => CargoChosen?.Invoke(row, slot, unit);

    /// <summary>Raised when the player cancels a drafted order in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no standing orders, so a cancel only takes a draft back.</para>
    /// <para>When to use: Subscribe while a battle is on screen, and release when it closes.</para>
    /// <para>Expected outcome: The unit's stand-in ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<UnitId>? OrderCancelled;

    /// <summary>Passes a cancelled order on to the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The panel and the Orders tab raise one event for the world and the battle, and the match routes it here in a battle.</para>
    /// <para>When to use: When the player cancels an order and <see cref="InBattle"/> is true.</para>
    /// <para>Expected outcome: <see cref="OrderCancelled"/> is raised.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit's stand-in ID.</param>
    public void CancelOrder(UnitId unit) => OrderCancelled?.Invoke(unit);

    /// <summary>The battle on screen that the player fights, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The hosts choose the battle's models when this is set.</para>
    /// <para>When to use: Read by the panel and callout hosts.</para>
    /// <para>Expected outcome: Null on the world map and in an observer's battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFace? Battle => _suspended || _battleInput is null ? null : _face?.Invoke();

    /// <summary>Gets the battle that a popup belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: A popup opens over a battle that the player fights and over one that they watch.</para>
    /// <para>When to use: By the callout host.</para>
    /// <para>Expected outcome: The battle the player fights or watches, or null on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleFace? PopupBattle => _suspended ? null : Battle ?? _watchedFace?.Invoke();

    /// <summary>Gets or sets whether a battle opens no popup now.</summary>
    /// <remarks>
    /// <para>Purpose: The world map takes no click while a turn plays back or waits on others, and a battle matches it (<see cref="AgentWars.Presentation.Battles.BattlePopups"/>).</para>
    /// <para>When to use: Set by the wiring each frame of a battle.</para>
    /// <para>Expected outcome: While true a click in a battle opens nothing. An open popup stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PopupsHeld { get; set; }

    /// <summary>Whether a battle that the player fights is the active map.</summary>
    /// <remarks>
    /// <para>Purpose: The same answer without making a face.</para>
    /// <para>When to use: By the hosts that only choose a path.</para>
    /// <para>Expected outcome: True between <see cref="EnterBattle"/> and <see cref="LeaveBattle"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle => !_suspended && _battleInput is not null;

    /// <summary>The active map's input.</summary>
    /// <remarks>
    /// <para>Purpose: Every read and command goes to the map on screen.</para>
    /// <para>When to use: By the members below.</para>
    /// <para>Expected outcome: The battle's input in a battle, the world's otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapInput Input => _suspended ? _world : _battleInput ?? _world;

    /// <summary>The selected units of the active map.</summary>
    /// <remarks>
    /// <para>Purpose: The panel and the rows show them.</para>
    /// <para>When to use: When drawing.</para>
    /// <para>Expected outcome: The selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitSelection Selection => Input.Selection;

    /// <summary>The aim of the active map.</summary>
    /// <remarks>
    /// <para>Purpose: The panel marks the aim button that is on.</para>
    /// <para>When to use: When drawing.</para>
    /// <para>Expected outcome: The aim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AimMode Aim => Input.Aim;

    /// <summary>The hex that the active map has picked.</summary>
    /// <remarks>
    /// <para>Purpose: The panel shows its facts when nothing is selected.</para>
    /// <para>When to use: When drawing.</para>
    /// <para>Expected outcome: A hex or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell? SelectedHex => Input.SelectedHex;

    /// <summary>Clears the active map's selection.</summary>
    /// <remarks>
    /// <para>Purpose: The panel's close button.</para>
    /// <para>When to use: When the player closes the panel.</para>
    /// <para>Expected outcome: No selection and no aim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear() => Input.Clear();

    /// <summary>Turns an aim on or off on the active map.</summary>
    /// <remarks>
    /// <para>Purpose: The panel's aim buttons.</para>
    /// <para>When to use: When one is pressed.</para>
    /// <para>Expected outcome: The aim toggles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The aim.</param>
    public void ToggleAim(AimMode mode) => Input.ToggleAim(mode);

    /// <summary>Selects units on the active map.</summary>
    /// <remarks>
    /// <para>Purpose: A row of the callout or of the Orders tab.</para>
    /// <para>When to use: When the player presses a row.</para>
    /// <para>Expected outcome: The selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="selection">The selection.</param>
    public void Select(UnitSelection selection) => Input.Select(selection);

    /// <summary>Drops a dismissed unit from the active map's selection.</summary>
    /// <remarks>
    /// <para>Purpose: A mercenary was dismissed. This only happens on the world map.</para>
    /// <para>When to use: When the host accepts the dismissal.</para>
    /// <para>Expected outcome: The unit leaves the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public void Dismissed(UnitId unit) => Input.Dismissed(unit);

    /// <summary>Cancels a scheduled callout of the active map.</summary>
    /// <remarks>
    /// <para>Purpose: A press on the popup cancels a callout that is due.</para>
    /// <para>When to use: By the popup layer.</para>
    /// <para>Expected outcome: True when one was scheduled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CancelScheduledCallout() => (_suspended ? _world : _battleInput ?? _watchedInput ?? _world).CancelScheduledCallout();

    /// <summary>Tells the theater which tooltip layer and which world tips to switch.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's tips replace the world's in the layer while a battle is on screen, and the world's come back after it.</para>
    /// <para>When to use: Once, when the match is built.</para>
    /// <para>Expected outcome: Later entries and exits switch the layer's hex tips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The tooltip layer, or null when the match has none.</param>
    /// <param name="world">The world's hex tips.</param>
    public void UseTips(TooltipLayer? layer, IHexTipSource? world)
    {
        _tipLayer = layer;
        _worldTips = world;
    }

    /// <summary>Makes a battle's input the active map.</summary>
    /// <remarks>
    /// <para>Purpose: The panels, the callout and the Orders tab now belong to the battle.</para>
    /// <para>When to use: When a shown battle view makes the client a party.</para>
    /// <para>Expected outcome: The events of the battle's input are forwarded and the world's are not. A second call replaces the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The battle's input.</param>
    /// <param name="face">Reads the battle as the panels need it.</param>
    /// <param name="tips">The battle's hex tips, or null to leave the layer as it is.</param>
    public void EnterBattle(MapInput input, Func<BattleFace?> face, IHexTipSource? tips = null)
    {
        LeaveBattle();
        if (_tipLayer is not null && tips is not null)
        {
            _tipLayer.Hex = tips;
        }

        _battleInput = input;
        _face = face;
        input.Changed += OnBattleChanged;
        input.CalloutRequested += OnBattleCallout;
        input.CalloutCancelled += OnBattleCancelled;
        Changed?.Invoke();
    }

    /// <summary>Shows the hex tips of a battle that the client only watches.</summary>
    /// <remarks>
    /// <para>Purpose: An observer has no battle input, so <see cref="EnterBattle"/> never runs, and the tips still follow the pointer.</para>
    /// <para>When to use: When a shown view does not make the client a party.</para>
    /// <para>Expected outcome: The tooltip layer reads the watched battle's tips until <see cref="LeaveBattle"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tips">The watched battle's hex tips.</param>
    public void WatchBattle(IHexTipSource tips)
    {
        if (_tipLayer is not null)
        {
            _tipLayer.Hex = tips;
        }
    }

    /// <summary>Forwards the popup requests of a battle that the player watches.</summary>
    /// <remarks>
    /// <para>Purpose: A player who watches a battle opens its unit popup, as they open one on the world map. The panels, the Orders tab and the selection stay the world's.</para>
    /// <para>When to use: Each time a watched view is shown to a player who does not observe.</para>
    /// <para>Expected outcome: <see cref="CalloutRequested"/> and <see cref="CalloutCancelled"/> carry the watched battle's clicks until <see cref="LeaveBattle"/>. An open popup is shown again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The watched battle's input, where no unit can be selected.</param>
    /// <param name="face">Reads the watched battle as the popup needs it.</param>
    public void WatchInput(MapInput input, Func<BattleFace?> face)
    {
        if (!ReferenceEquals(_watchedInput, input))
        {
            _watchedInput = input;
            input.CalloutRequested += OnBattleCallout;
            input.CalloutCancelled += OnBattleCancelled;
        }

        _watchedFace = face;
        Changed?.Invoke();
    }

    /// <summary>Releases the input of a watched battle.</summary>
    /// <remarks>
    /// <para>Purpose: No event of a closed battle stays subscribed, and its popup closes.</para>
    /// <para>When to use: By <see cref="LeaveBattle"/>.</para>
    /// <para>Expected outcome: Nothing is forwarded from it any more. Does nothing with no watched input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void StopWatchingInput()
    {
        if (_watchedInput is null)
        {
            return;
        }

        if (GodotObject.IsInstanceValid(_watchedInput))
        {
            _watchedInput.CalloutRequested -= OnBattleCallout;
            _watchedInput.CalloutCancelled -= OnBattleCancelled;
        }

        _watchedInput = null;
        _watchedFace = null;
        CalloutCancelled?.Invoke();
    }

    /// <summary>Makes the world the active map again.</summary>
    /// <remarks>
    /// <para>Purpose: Releases every event of the battle's input.</para>
    /// <para>When to use: When the battle closes, or when a later view no longer makes the client a party.</para>
    /// <para>Expected outcome: Nothing of the battle is subscribed any more. Does nothing outside a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void LeaveBattle()
    {
        StopWatchingInput();
        PopupsHeld = false;
        if (_battleInput is null)
        {
            if (_tipLayer is not null && GodotObject.IsInstanceValid(_tipLayer) && !ReferenceEquals(_tipLayer.Hex, _worldTips))
            {
                _tipLayer.Hex = _worldTips;
            }

            return;
        }

        if (GodotObject.IsInstanceValid(_battleInput))
        {
            _battleInput.Changed -= OnBattleChanged;
            _battleInput.CalloutRequested -= OnBattleCallout;
            _battleInput.CalloutCancelled -= OnBattleCancelled;
        }

        _battleInput = null;
        _face = null;
        if (_tipLayer is not null && GodotObject.IsInstanceValid(_tipLayer))
        {
            _tipLayer.Hex = _worldTips;
        }

        CalloutCancelled?.Invoke();
        Changed?.Invoke();
    }

    /// <summary>Says that the battle's face changed without the input changing.</summary>
    /// <remarks>
    /// <para>Purpose: A draft, a playback or a new view changes what the panels show.</para>
    /// <para>When to use: By the battle's order input.</para>
    /// <para>Expected outcome: The panels draw again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void FaceChanged() => Changed?.Invoke();

    /// <summary>Releases the events of the world's input.</summary>
    /// <remarks>
    /// <para>Purpose: The world's input outlives nothing, but the theater lets go of it on its own.</para>
    /// <para>When to use: When the match closes.</para>
    /// <para>Expected outcome: No event is forwarded afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        LeaveBattle();
        if (GodotObject.IsInstanceValid(_world))
        {
            _world.Changed -= OnWorldChanged;
            _world.CalloutRequested -= OnWorldCallout;
            _world.CalloutCancelled -= OnWorldCancelled;
        }
    }

    private void OnWorldChanged()
    {
        if (_battleInput is null || _suspended)
        {
            Changed?.Invoke();
        }
    }

    private void OnWorldCallout(UnitPile pile, Vector2 at, bool shift)
    {
        if (_suspended || (_battleInput is null && _watchedInput is null))
        {
            CalloutRequested?.Invoke(pile, at, shift);
        }
    }

    private void OnWorldCancelled()
    {
        if (_battleInput is null || _suspended)
        {
            CalloutCancelled?.Invoke();
        }
    }

    private void OnBattleChanged() => Changed?.Invoke();

    /// <summary>Forwards a popup request of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: One handler for a battle that the player fights and for one that they watch.</para>
    /// <para>When to use: Subscribed by <see cref="EnterBattle"/> and <see cref="WatchInput"/>.</para>
    /// <para>Expected outcome: The request is dropped while <see cref="PopupsHeld"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pile">The stack.</param>
    /// <param name="at">Where the popup opens.</param>
    /// <param name="shift">Whether Shift was held.</param>
    private void OnBattleCallout(UnitPile pile, Vector2 at, bool shift)
    {
        if (!PopupsHeld)
        {
            CalloutRequested?.Invoke(pile, at, shift);
        }
    }

    private void OnBattleCancelled() => CalloutCancelled?.Invoke();
}
