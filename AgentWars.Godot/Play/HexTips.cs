using System.Collections.Frozen;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>Decides when a hex may speak, and what it says.</summary>
/// <remarks>
/// <para>Purpose: The hex tooltip shows after the pointer rests on a hex, as in Electron. It stays hidden over a panel, while a popup or a dialog is open, while a button is held, and, while a unit is selected, unless Shift is held or a turn plays back.</para>
/// <para>When to use: Make one for a match or a replay, give it each view, and set it as the tip layer's hex source.</para>
/// <para>Expected outcome: The text of a hex is made once per hex and view, when the dwell ends.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HexTips : IHexTipSource
{
    /// <summary>Gives the hex under the pointer, or null.</summary>
    private readonly Func<HexCell?> _pointer;

    /// <summary>Tells whether a unit is selected, so that the pointer is aiming a march.</summary>
    private readonly Func<bool> _aiming;

    /// <summary>Tells whether a popup, the stack callout or a turn's playback takes the pointer.</summary>
    private readonly Func<(bool Popup, bool Playing)> _busy;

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
    /// <param name="aiming">Tells whether a unit is selected.</param>
    /// <param name="busy">Tells whether a popup is open and whether a turn plays back.</param>
    public HexTips(Func<HexCell?> pointer, Func<bool> aiming, Func<(bool Popup, bool Playing)> busy)
    {
        _pointer = pointer;
        _aiming = aiming;
        _busy = busy;
    }

    /// <inheritdoc />
    public int Version { get; private set; }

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
    public void SetView(GameMap map, MatchView view, SeatId? viewer)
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
        Version++;
    }

    /// <inheritdoc />
    public HexCell? Candidate()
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

        return !playing && _aiming() && !Input.IsKeyPressed(Key.Shift) ? null : hex;
    }

    /// <inheritdoc />
    public TipText? Describe(HexCell cell)
    {
        if (_map is null || _view is null)
        {
            return null;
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

        return HexTooltip.Describe(_context, cell);
    }
}
