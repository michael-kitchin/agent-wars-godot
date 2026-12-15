using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Decides when a hex may speak, and what it says.</summary>
/// <remarks>
/// <para>Purpose: The hex tooltip shows after the pointer rests on a hex, as in Electron. It stays hidden over a panel, while a popup or a dialog is open and while a button is held. While a unit is selected the pointer is aiming, and the tip speaks of the order, unless Shift is held or a turn plays back.</para>
/// <para>When to use: Make one for a match or a replay, give it each view, and set it as the tip layer's hex source.</para>
/// <para>Expected outcome: The text of a hex is made once per hex and view, when the dwell ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HexTips : IHexTipSource
{
    /// <summary>Gives the hex under the pointer, or null.</summary>
    private readonly Func<HexCell?> _pointer;

    /// <summary>Gives the selection and the aim, which decide whether the pointer is aiming an order.</summary>
    private readonly Func<OrderAiming> _aiming;

    /// <summary>The selection and aim that the last version was made for.</summary>
    private OrderAiming _lastAiming;

    /// <summary>The number of changes so far.</summary>
    private int _version;

    /// <summary>Whether the last tip described hides itself after the pointer stops.</summary>
    private bool _transient;

    /// <summary>Tells whether a popup, the stack callout or a turn's playback takes the pointer.</summary>
    private readonly Func<(bool Popup, bool Playing)> _busy;

    /// <summary>Gives the hex and the unit of the coin under the pointer when the hex holds that one unit.</summary>
    private readonly Func<(HexCell Cell, UnitId Unit)?> _loneCoin;

    /// <summary>The Bonuses tips of the view's own units.</summary>
    private UnitBonusTips? _bonusTips;

    /// <summary>The map that the current view is on.</summary>
    private GameMap? _map;

    /// <summary>The hex codes of the current map.</summary>
    private FrozenDictionary<HexCell, string> _codes = FrozenDictionary<HexCell, string>.Empty;

    /// <summary>The map that <see cref="_codes"/> was made for.</summary>
    private string? _codesMap;

    /// <summary>The current view.</summary>
    private MatchView? _view;

    /// <summary>The seat that looks, or null for every side.</summary>
    private SeatId? _viewer;

    /// <summary>The context of the current view, made when first needed.</summary>
    private HexTooltipContext? _context;

    /// <summary>The flag atlas of the current map.</summary>
    private FlagAtlas? _atlas;

    /// <summary>Creates the hex tips.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the match's state as functions, so the class holds no reference to the screens.</para>
    /// <para>When to use: Once per match or replay.</para>
    /// <para>Expected outcome: Hex tips with no view yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pointer">Gives the hex under the pointer.</param>
    /// <param name="aiming">Gives the selection and the aim.</param>
    /// <param name="busy">Tells whether a popup is open and whether a turn plays back.</param>
    public HexTips(Func<HexCell?> pointer, Func<OrderAiming> aiming, Func<(bool Popup, bool Playing)> busy, Func<(HexCell Cell, UnitId Unit)?> loneCoin)
    {
        _loneCoin = loneCoin;
        _pointer = pointer;
        _aiming = aiming;
        _busy = busy;
    }

    /// <inheritdoc />
    public int Version
    {
        get
        {
            OrderAiming now = _aiming();
            if (!Same(now, _lastAiming))
            {
                _lastAiming = now;
                _version++;
            }

            return _version;
        }
    }

    /// <inheritdoc />
    public bool Transient => _transient;

    /// <inheritdoc />
    public FlagAtlas? Flags => _atlas;

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: The tooltip reads the seat's latest view.</para>
    /// <para>When to use: Whenever the match shows a view.</para>
    /// <para>Expected outcome: The next description reads this view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat that looks, or null for every side.</param>
    public void SetView(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<UnitBirth> births = default)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        if (!ReferenceEquals(_map, map))
        {
            _atlas = FlagAtlas.Load(map);
        }

        _map = map;
        _view = view;
        _viewer = viewer;
        _context = null;
        _bonusTips = new UnitBonusTips(map, view, births);
        _version++;
    }

    /// <inheritdoc />
    public HexTipTarget? Candidate()
    {
        if (_map is null || Input.IsMouseButtonPressed(MouseButton.Left) || _pointer() is not { } hex)
        {
            return null;
        }

        (bool popup, bool playing) = _busy();
        if (popup)
        {
            return null;
        }

        if (!playing && _loneCoin() is { } lone && _bonusTips?.For(lone.Unit) is not null)
        {
            return new HexTipTarget(lone.Cell, false, lone.Unit);
        }

        return new HexTipTarget(hex, !playing && Ordering());
    }

    /// <summary>Tells whether the pointer is aiming an order, which the hex tip leaves to the order tips.</summary>
    /// <remarks>
    /// <para>Purpose: A selected unit aims a march or an aimed order, unless Shift is held to inspect.</para>
    /// <para>When to use: By <see cref="Candidate"/>.</para>
    /// <para>Expected outcome: True while units are selected and Shift is up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool Ordering() => !_aiming().Selection.IsDefaultOrEmpty && !Input.IsKeyPressed(Key.Shift);

    /// <summary>Tells whether two aims are the same.</summary>
    /// <remarks>
    /// <para>Purpose: An order tip is described again when the selection or the aim changes.</para>
    /// <para>When to use: By <see cref="Version"/>.</para>
    /// <para>Expected outcome: True when the aim, the air strike's target and the selected units are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">One aim.</param>
    /// <param name="right">The other aim.</param>
    private static bool Same(OrderAiming left, OrderAiming right) =>
        left.Aim == right.Aim
        && left.Strike == right.Strike
        && (left.Selection.IsDefaultOrEmpty ? right.Selection.IsDefaultOrEmpty : !right.Selection.IsDefaultOrEmpty && left.Selection.SequenceEqual(right.Selection));

    /// <inheritdoc />
    public TipText? Describe(HexTipTarget target)
    {
        _transient = false;
        if (_map is null || _view is null)
        {
            return null;
        }

        if (target.Unit is { } lone)
        {
            return _bonusTips?.For(lone);
        }

        if (_context is null)
        {
            if (!string.Equals(_codesMap, _map.Profile.Id, StringComparison.Ordinal))
            {
                _codes = HexCodes.For(_map);
                _codesMap = _map.Profile.Id;
            }

            _context = new HexTooltipContext(_map, PlanningState.From(_map, _view), _viewer, _codes);
        }

        if (!target.Ordering)
        {
            return HexTooltip.Describe(_context, target.Cell);
        }

        OrderAiming aiming = _aiming();
        if (_viewer is not { } seat)
        {
            return null;
        }

        OrderTip? tip = OrderTips.Describe(_map, _context.State, seat, new PlanRequest { Selection = aiming.Selection, Target = target.Cell, Mode = aiming.Aim, StrikeTarget = aiming.Strike });
        _transient = tip?.Transient ?? false;
        return tip?.Text;
    }
}
