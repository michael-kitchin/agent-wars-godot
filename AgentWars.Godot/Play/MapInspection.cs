using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Diagnostics;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The map's inspection layers: icons, labels, codes and the held key.</summary>
/// <remarks>
/// <para>Purpose: Keeps what the minimap's tabs and the T key turn on, and gives the layer the overlays of the board that is shown.</para>
/// <para>When to use: The match map makes one. The chrome sets <see cref="Tabs"/>, and the client gives each view to <see cref="SetView"/>.</para>
/// <para>Expected outcome: The map writes on its hexes as the layers say, and hides the terrain's fill while T is held.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MapInspection
{
    /// <summary>The layer that writes on the hexes.</summary>
    private readonly InspectionLayer _layer;

    /// <summary>The overlays made for the board and view, by the layers that made them.</summary>
    private readonly Dictionary<InspectionLayers, ImmutableArray<HexOverlay>> _overlays = [];

    /// <summary>The layers that the tabs chose.</summary>
    private InspectionLayers _tabs = InspectionLayers.Default;

    /// <summary>The map of the last view.</summary>
    private GameMap? _map;

    /// <summary>The last view.</summary>
    private MatchView? _view;

    /// <summary>The seat that looks, or null for every side.</summary>
    private SeatId? _viewer;

    /// <summary>The hex codes of the map, made once for each map.</summary>
    private FrozenDictionary<HexCell, string>? _codes;

    /// <summary>The map that the codes were made for.</summary>
    private GameMap? _codesMap;

    /// <summary>The context that the overlays read, made when first needed for a view.</summary>
    private HexTooltipContext? _context;

    /// <summary>The board that the cached overlays were made for.</summary>
    private MapBoard? _board;

    /// <summary>Makes the inspection of a map.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the layer that it feeds.</para>
    /// <para>When to use: Once, by the match map, after the layer is made.</para>
    /// <para>Expected outcome: An inspection with the default layers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The layer.</param>
    public MapInspection(InspectionLayer layer) => _layer = layer;

    /// <summary>The layers that show now: the tabs and the held key.</summary>
    /// <remarks>
    /// <para>Purpose: The ground reads whether its fill is hidden.</para>
    /// <para>When to use: When the looks of the cells are made.</para>
    /// <para>Expected outcome: The layers of the last frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public InspectionLayers Layers { get; private set; } = InspectionLayers.Default;

    /// <summary>The layers that the minimap's tabs chose.</summary>
    /// <remarks>
    /// <para>Purpose: The tabs outlast a match, so the chrome sets them.</para>
    /// <para>When to use: When a tab changes.</para>
    /// <para>Expected outcome: The map follows within a frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public InspectionLayers Tabs
    {
        get => _tabs;
        set => _tabs = value with { Held = false };
    }

    /// <summary>Gives the inspection the view that the labels read.</summary>
    /// <remarks>
    /// <para>Purpose: Capacity, queues and weather come from the seat's view, not from the board.</para>
    /// <para>When to use: Whenever the client shows a view or a replay's frame.</para>
    /// <para>Expected outcome: The overlays are made again when they are next needed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat that looks, or null for every side.</param>
    public void SetView(GameMap map, MatchView view, SeatId? viewer)
    {
        _map = map;
        _view = view;
        _viewer = viewer;
        _context = null;
        _overlays.Clear();
    }

    /// <summary>Follows the held key and keeps the layer current.</summary>
    /// <remarks>
    /// <para>Purpose: A change of layers or of board makes the overlays again, and the layer lays itself out for the camera.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The layer holds the overlays of the layers that show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewport">The viewport that holds the interface and the camera.</param>
    /// <param name="board">The board that is shown, or null before the first view.</param>
    /// <param name="pose">The camera's pose.</param>
    /// <param name="aspect">The window's width divided by its height.</param>
    /// <returns>True when the terrain's fill was hidden or shown again, so the ground must be redrawn.</returns>
    public bool Follow(Viewport viewport, MapBoard? board, CameraPose pose, double aspect)
    {
        InspectionLayers layers = _tabs with { Held = InspectionKey.IsHeld(viewport) };
        bool fill = layers.FillHidden != Layers.FillHidden;
        bool changed = layers != Layers || !ReferenceEquals(_board, board);
        Layers = layers;
        if (changed && board is not null && _view is not null)
        {
            if (!ReferenceEquals(_board, board))
            {
                _overlays.Clear();
                _board = board;
            }

            if (!_overlays.TryGetValue(layers, out ImmutableArray<HexOverlay> made))
            {
                long started = Stopwatch.GetTimestamp();
                made = HexOverlays.Of(ContextOfView(), board, layers);
                _overlays[layers] = made;
                GameLog.Debug("Made {0} hex overlays in {1} ms", made.Length, (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            }

            _layer.SetOverlays(made);
        }

        _layer.Update(viewport.GetCamera3D(), pose, aspect);
        return fill;
    }

    /// <summary>Gives the context that the overlays read.</summary>
    /// <remarks>
    /// <para>Purpose: Making the planning state of a view takes a few milliseconds, so it is made once for each view.</para>
    /// <para>When to use: By <see cref="Follow"/>.</para>
    /// <para>Expected outcome: The context of the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexTooltipContext ContextOfView()
    {
        GameMap map = _map!;
        if (!ReferenceEquals(_codesMap, map) || _codes is null)
        {
            _codes = HexCodes.For(map);
            _codesMap = map;
        }

        return _context ??= new HexTooltipContext(map, PlanningState.From(map, _view!), _viewer, _codes);
    }
}
