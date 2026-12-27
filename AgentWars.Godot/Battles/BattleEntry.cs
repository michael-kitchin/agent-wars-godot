using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The two ways into a battle from the world map: the list and the markers.</summary>
/// <remarks>
/// <para>Purpose: Shows the Tactical Battles list when the host offers battles at the end of a turn, and the magnifier markers on contested hexes during planning, and sends the player's answer or start request. The rules for the list's words and for which hexes get a marker are in <c>AgentWars.Presentation</c>; the host validates every request.</para>
/// <para>When to use: One for a match with a played seat, owned by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: One answer for each offer, and at most one start request in flight.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleEntry : IDisposable
{
    private readonly BattleHostParts _parts;

    private readonly BattleWorld _world;

    private readonly Func<bool> _active;

    private readonly System.Collections.Frozen.FrozenDictionary<HexCell, string> _codes;

    private readonly BattleMarkerLayer _layer = new() { Name = "BattleMarkers" };

    private ImmutableArray<HexCell> _hexes = [];

    /// <summary>The contested hexes of the newest world view, or null until they are worked out. They need the whole board, so they are worked out once for each view and not in each frame.</summary>
    private ImmutableArray<HexCell>? _contested;

    private bool _shown;

    private bool _starting;

    private int _offerTurn;

    private FlagAtlas? _flags;

    /// <summary>Makes the entry and puts its marker layer on the chrome.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the list's answer and the markers' click.</para>
    /// <para>When to use: Once, when the battle host is made.</para>
    /// <para>Expected outcome: A hidden list and no markers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">The match's parts.</param>
    /// <param name="world">The world's latest facts.</param>
    /// <param name="active">Whether a battle is active or waits.</param>
    public BattleEntry(BattleHostParts parts, BattleWorld world, Func<bool> active)
    {
        _parts = parts;
        _world = world;
        _active = active;
        _codes = AgentWars.Core.Maps.HexCodes.For(parts.Map);
        _layer.ScreenOf = parts.World.ScreenOf;
        _layer.RightEdge = parts.Chrome.ConsoleLeft;
        parts.Chrome.AddChild(_layer);
        parts.Chrome.MoveChild(_layer, parts.Chrome.Markers.GetIndex() + 1);
        _layer.Pressed += Press;
        parts.Chrome.Ends.BattleList.Answered += Answer;
        parts.Chrome.Ends.BattleList.Area = () =>
        {
            VisibleMapArea area = VisibleMapArea.Of(parts.Chrome.Size.X, parts.Chrome.Size.Y, parts.Chrome.ConsoleLeft(), TopBar.BarHeight);
            return new Rect2((float)area.Left, (float)area.Top, (float)area.Width, (float)area.Height);
        };
    }

    /// <summary>Notes that a world view is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A new view means new contested hexes.</para>
    /// <para>When to use: Each time a world view is shown.</para>
    /// <para>Expected outcome: The markers are rebuilt on the next frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Changed()
    {
        _shown = false;
        _contested = null;
    }

    /// <summary>Shows or hides the markers as the world and the camera change.</summary>
    /// <remarks>
    /// <para>Purpose: Markers show from the build markers' zoom, and not while a turn plays, a battle is active or the client observes.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The layer holds the right hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Process()
    {
        bool zoomed = BattleMarkers.ZoomShown(_parts.World.Rig.Pose.Distance, _parts.World.Rig.OpeningDistance);
        bool blocked = _world.Observing || _world.InBattle || _active() || _parts.WorldBusy() || !zoomed;
        ImmutableArray<HexCell> wanted = blocked || _world.View is not { } view ? [] : _contested ??= MarkersOf(view);
        if (_shown && wanted.SequenceEqual(_hexes))
        {
            return;
        }

        _shown = true;
        _hexes = wanted;
        _layer.SetMarkers(wanted);
    }

    /// <summary>Answers or shows an offer.</summary>
    /// <remarks>
    /// <para>Purpose: The host waits for the answer. An observer's offer is answered at once, and so is a player's while the tick is off. Otherwise the list opens.</para>
    /// <para>When to use: When the host offers battles.</para>
    /// <para>Expected outcome: One answer now or after the player chose.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="offer">The offer.</param>
    public void Take(BattleOffered offer)
    {
        if (_world.Observing)
        {
            _parts.Session.ChooseBattle(offer.TurnNumber, BattleOfferAnswer.For([.. offer.Offered.Select(row => row.Hex)], true));
        }
        else if (_parts.OfferOn())
        {
            Offer(offer);
        }
        else
        {
            _parts.Session.ChooseBattle(offer.TurnNumber, null);
        }
    }

    /// <summary>Shows the list for an offer.</summary>
    /// <remarks>
    /// <para>Purpose: The host waits for the answer, so the list opens at once. The Settings dialog closes when it opens.</para>
    /// <para>When to use: When a player's seat is offered battles.</para>
    /// <para>Expected outcome: The dialog is open with the model of the offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="offer">The offer.</param>
    private void Offer(BattleOffered offer)
    {
        _offerTurn = offer.TurnNumber;
        _parts.Chrome.Options.Dialog.Close();
        if (_world.View is not { } view)
        {
            _parts.Session.ChooseBattle(offer.TurnNumber, null);
            return;
        }

        OfferHex Row(OfferedHex hex) => new(hex.Hex, hex.Yours, [.. hex.Others.Select(party => BattleListModel.SideOf(_parts.Map, view, party.Side, party.Units))]);
        string name = _world.Viewer is { } seat && view.Seats.FirstOrDefault(row => row.Id == seat) is { } summary ? SideNames.Of(_parts.Map, summary) : SideNames.HumanName;
        var own = new OfferSide(name, string.Empty, _world.Viewer is { } viewer ? AgentWars.Core.State.Owner.Of(viewer) : null);
        var context = new AgentWars.Presentation.Tooltips.HexTooltipContext(_parts.Map, AgentWars.Presentation.Orders.PlanningState.From(_parts.Map, view), _world.Viewer, _codes);
        BattleListModel model = BattleListModel.Of([.. offer.Offered.Select(Row)], [.. offer.WorldMapOnly.Select(Row)], hex => _codes.GetValueOrDefault(hex, "?"), own, hex => AgentWars.Presentation.Tooltips.HexTooltip.Describe(context, hex));
        _flags ??= FlagAtlas.Load(_parts.Map);
        _parts.Chrome.Ends.BattleList.Offer(model, _flags);
    }

    /// <summary>Clears the start request in flight.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal or the battle's arrival ends the request, and the next click may start one.</para>
    /// <para>When to use: When the host refuses a request or a battle arrives.</para>
    /// <para>Expected outcome: Clicks start a battle again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Settled() => _starting = false;

    /// <summary>Frees the marker layer.</summary>
    /// <remarks>
    /// <para>Purpose: The layer belongs to the chrome, which outlives this object only briefly.</para>
    /// <para>When to use: When the match ends.</para>
    /// <para>Expected outcome: The layer is freed and the list no longer answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        _parts.Chrome.Ends.BattleList.Answered -= Answer;
        _parts.Chrome.Ends.BattleList.Area = null;
        _layer.QueueFree();
    }

    private ImmutableArray<HexCell> MarkersOf(MatchView view)
    {
        MapBoard board = MapBoard.Create(_parts.Map, view, _world.Viewer, _world.Observing);
        return BattleMarkers.Of(new BattleMarkerFacts
        {
            Player = _world.Viewer,
            Planning = view.Phase == AgentWars.Core.State.MatchPhase.Planning,
            Allowed = view.Settings.Battles.WithHumans,
            Fought = view.Own.FoughtThisTurn,
            Board = board,
            IsKnown = board.IsExplored,
            IsHuman = owner => owner.Seat is { } seat && view.Seats.Any(row => row.Id == seat && row.Kind == SeatKind.Human),
        });
    }

    private void Press(HexCell cell, bool shift)
    {
        if (_starting || (!shift && !_parts.World.Input.Selection.IsEmpty))
        {
            return;
        }

        _starting = true;
        _parts.Session.StartBattle(cell);
    }

    private void Answer(HexCell? fight) => _parts.Session.ChooseBattle(_offerTurn, fight);
}
