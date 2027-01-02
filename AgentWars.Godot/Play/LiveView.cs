using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Replay;
using AgentWars.Core.Geometry;

namespace AgentWars.Godot.Play;

/// <summary>Draws the view of the live match on the map and in the interface, and puts it back after a replay.</summary>
/// <remarks>
/// <para>Purpose: A view reaches the screen in two parts, the map and its overlays and then the interface. The replay of a past turn draws over the same screen, so what the live match showed last must be kept and drawn again when the replay ends.</para>
/// <para>When to use: One for each played match. The playback runner's show step calls <see cref="Draw"/> and <see cref="Update"/>, and the replay calls <see cref="ShowPast"/> and <see cref="Restore"/>.</para>
/// <para>Expected outcome: The map, the overlays and the interface show the same view together.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LiveView
{
    /// <summary>The map on screen.</summary>
    private readonly MatchMap _map;

    /// <summary>The interface over the match.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>The match's map.</summary>
    private readonly GameMap _gameMap;

    /// <summary>The input that turns clicks into orders.</summary>
    private readonly OrderInput _orders;

    /// <summary>Decides when a hex may speak.</summary>
    private readonly HexTips _tips;

    /// <summary>The hex that the <c>look</c> option names.</summary>
    private readonly HexCell? _look;

    /// <summary>Makes the drawing of a match's views.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the parts that a view is drawn on.</para>
    /// <para>When to use: Once, when the match screen is built.</para>
    /// <para>Expected outcome: A drawing that has shown nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map on screen.</param>
    /// <param name="chrome">The interface.</param>
    /// <param name="gameMap">The match's map.</param>
    /// <param name="orders">The order input.</param>
    /// <param name="tips">The hex tips.</param>
    /// <param name="look">The first-view target of the <c>look</c> option, or null.</param>
    public LiveView(MatchMap map, MatchChrome chrome, GameMap gameMap, OrderInput orders, HexTips tips, HexCell? look)
    {
        _map = map;
        _chrome = chrome;
        _gameMap = gameMap;
        _orders = orders;
        _tips = tips;
        _look = look;
    }

    /// <summary>Gets the view that was shown last, or null before the first.</summary>
    public PlaybackRunner.PendingView? Shown { get; private set; }

    /// <summary>Draws the board, the inspection, the order input and the tips of a view.</summary>
    /// <remarks>
    /// <para>Purpose: The first part of showing a view, before the battle state notes it.</para>
    /// <para>When to use: When a view's turn is over or has nothing to show.</para>
    /// <para>Expected outcome: The map shows the view's board and the overlays follow it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public void Draw(PlaybackRunner.PendingView view)
    {
        Shown = view;
        SeatId? player = view.Board.IsObserving ? null : view.Viewer;
        _map.Show(view.Board, _look);
        _map.Inspection.SetView(_gameMap, view.View, player);
        _orders.SetView(view.View, view.Board, player);
        _tips.SetView(_gameMap, view.View, player, view.Births);
    }

    /// <summary>Takes the live turn's order lines off the map while a past step shows.</summary>
    /// <remarks>
    /// <para>Purpose: The lines belong to the present, not to the turn or beat on screen.</para>
    /// <para>When to use: When playback starts. <see cref="Restore"/> lets them back.</para>
    /// <para>Expected outcome: No order line shows, also when the pointer moves over the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void HideOrders() => _orders.Hide(true);

    /// <summary>Shows a view in the interface.</summary>
    /// <remarks>
    /// <para>Purpose: The second part of showing a view: the options right and the console, top bar and panels.</para>
    /// <para>When to use: After <see cref="Draw"/> and the battle state's note.</para>
    /// <para>Expected outcome: The interface shows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public void Update(PlaybackRunner.PendingView view)
    {
        _chrome.Options.CanChange = view.CanChangeOptions;
        _chrome.Update(_gameMap, view.View, view.Board, view.Seats, view.Viewer, view.Births);
    }

    /// <summary>Shows a frame of the replay in the interface.</summary>
    /// <remarks>
    /// <para>Purpose: The player draws the board. This updates the top bar and the console, with every seat ready so that no chip shows a running clock, and the inspection and the tips.</para>
    /// <para>When to use: When the replay shows a step or starts the animation into it.</para>
    /// <para>Expected outcome: The interface shows the frame's view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The frame.</param>
    public void ShowPast(ReplayFrame frame)
    {
        SeatId? player = frame.Board.IsObserving ? null : frame.Board.Viewer;
        ImmutableArray<SeatStatus> seats = [.. frame.View.Seats.Select(seat => new SeatStatus(seat.Id, seat.Kind, seat.Nickname ?? string.Empty, SeatPhase.Ready))];
        _chrome.Mercenaries = frame.Mercenaries;
        _chrome.Update(_gameMap, frame.View, frame.Board, seats, player);
        _tips.SetView(_gameMap, frame.View, player);
        _map.Inspection.SetView(_gameMap, frame.View, player);
    }

    /// <summary>Draws the view that the live match showed last, after the replay.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the replay shows the present. The drafts of the live turn stay, because the order input still holds that turn.</para>
    /// <para>When to use: When the replay is left.</para>
    /// <para>Expected outcome: The map and the interface show the last live view again. Nothing happens before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Restore()
    {
        _chrome.Mercenaries = null;
        _orders.Hide(false);
        if (Shown is not { } view)
        {
            return;
        }

        SeatId? player = view.Board.IsObserving ? null : view.Viewer;
        _map.Show(view.Board, null);
        _map.Inspection.SetView(_gameMap, view.View, player);
        _orders.SetView(view.View, view.Board, player);
        _tips.SetView(_gameMap, view.View, player, view.Births);
        Update(view);
    }
}
