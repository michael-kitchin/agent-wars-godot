using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Godot.Play;

/// <summary>Runs the console's Build tab.</summary>
/// <remarks>
/// <para>Purpose: Makes the tab's model from each view, keeps its filter and selection, and carries out what a press decides: an edit goes to the host, a row sends the camera to its hex and opens its popup there, Edit Selected opens the popup of the selected hexes, and Select All selects every listed build hex.</para>
/// <para>When to use: The match screen makes one after the build host is attached, and tells it of each view and each frame.</para>
/// <para>Expected outcome: The tab follows the view and the playback. An observer gets no model, because the tab is off then.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BuildTabHost
{
    /// <summary>The match screen.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the console with the tab, the build host and the playback flag.</para>
    /// <para>When to use: Read on every press and draw.</para>
    /// <para>Expected outcome: The match's one chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchChrome _chrome;

    /// <summary>The map, whose camera glides to a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Glides the camera to a card's hex.</para>
    /// <para>When to use: When a card or Edit Selected is pressed.</para>
    /// <para>Expected outcome: The match's one map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchMap _map;

    /// <summary>Sends an edit to the host with the turn it was made on.</summary>
    /// <remarks>
    /// <para>Purpose: A Keep building pill sends its change at once, as the popup's checkbox does.</para>
    /// <para>When to use: When a pill press gives an edit.</para>
    /// <para>Expected outcome: The edit reaches the host session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Action<SeatEdit, int> _send;

    /// <summary>The tab's choices.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the filter and the selected cards across views and presses.</para>
    /// <para>When to use: Replaced by each press, filter choice and view.</para>
    /// <para>Expected outcome: The state the tab is drawn with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BuildTabState _state = BuildTabState.Start;

    /// <summary>The model on show, or null before the first view and while observing.</summary>
    /// <remarks>
    /// <para>Purpose: What the tab draws and what a press is checked against.</para>
    /// <para>When to use: Made on each view for a playing seat.</para>
    /// <para>Expected outcome: The current model, or null when the tab is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BuildTabModel? _model;

    /// <summary>The view on show.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the turn that an edit is sent with.</para>
    /// <para>When to use: Set on each view and read when a pill sends an edit.</para>
    /// <para>Expected outcome: The latest view, or null before the first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MatchView? _view;

    /// <summary>Whether playback ran when the tab was last drawn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host draw again only when playback starts or ends.</para>
    /// <para>When to use: Compared with the chrome's playback flag each frame.</para>
    /// <para>Expected outcome: The flag that the last draw used.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private bool _playing;

    /// <summary>Makes the host and listens to the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Connects the tab's events.</para>
    /// <para>When to use: Once, when the match screen is built.</para>
    /// <para>Expected outcome: Presses reach this host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match screen.</param>
    /// <param name="map">The map.</param>
    /// <param name="send">Sends an edit to the host.</param>
    public BuildTabHost(MatchChrome chrome, MatchMap map, Action<SeatEdit, int> send)
    {
        _chrome = chrome;
        _map = map;
        _send = send;
        Chrome.BuildTab tab = chrome.Console.Build;
        tab.Pressed += OnPressed;
        tab.FilterChosen += filter =>
        {
            _state = _state.Choose(filter);
            Redraw();
        };
        tab.EditSelectedPressed += OnEditSelected;
        tab.SelectAllPressed += () =>
        {
            if (_model is { } model && _state.CanSelectAll(model))
            {
                _state = _state.SelectAll(model);
                Redraw();
            }
        };
    }

    /// <summary>Takes a new view.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the model and drops selected hexes that are no longer build hexes.</para>
    /// <para>When to use: After the chrome and the build host have taken the view.</para>
    /// <para>Expected outcome: The tab shows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="player">The viewing seat, or null for an observer.</param>
    public void OnView(GameMap map, MatchView view, SeatId? player)
    {
        _view = view;
        if (player is null)
        {
            _model = null;
            return;
        }

        var context = new HexTooltipContext(map, PlanningState.From(map, view), player, HexCodes.For(map));
        _model = BuildTabModel.Create(context, view, _chrome.Builds.HireHexes);
        _state = _state.Keeping(_model);
        Redraw();
    }

    /// <summary>Follows the playback.</summary>
    /// <remarks>
    /// <para>Purpose: The pills and the button are off while a turn plays back.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The tab is drawn again when playback starts or ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Process()
    {
        if (_chrome.Playing != _playing)
        {
            Redraw();
        }
    }

    /// <summary>Draws the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tab its model and choices.</para>
    /// <para>When to use: After any change.</para>
    /// <para>Expected outcome: The tab matches the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        _playing = _chrome.Playing;
        if (_model is not null)
        {
            _chrome.Console.ShowBuild(_model, _state, _playing);
        }
    }

    /// <summary>Carries out a press on a card or a pill.</summary>
    /// <remarks>
    /// <para>Purpose: An edit is sent, and a hex to open gets the camera and then its popup.</para>
    /// <para>When to use: When the tab raises a press.</para>
    /// <para>Expected outcome: The state follows the press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="press">The press.</param>
    private void OnPressed(BuildTabPress press)
    {
        if (_model is null || _view is null)
        {
            return;
        }

        BuildTabStep step = _state.Press(press, _model, _chrome.Playing);
        _state = step.State;
        if (step.Edit is { } edit)
        {
            _send(edit, _view.TurnNumber);
        }

        if (step.Open is { } cell)
        {
            _map.FocusOn(cell);
            _chrome.Builds.OpenListed([cell]);
        }

        Redraw();
    }

    /// <summary>Opens the popup of the selected cards.</summary>
    /// <remarks>
    /// <para>Purpose: The camera glides to the first selected hex, the hexes are selected on the map, and the popup opens there: the multi-hex popup seeded from the first hex's queue for two or more, and the hex's own popup for one.</para>
    /// <para>When to use: When Edit Selected is pressed.</para>
    /// <para>Expected outcome: The tab's own selection is cleared, and the popup owns it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void OnEditSelected()
    {
        if (_model is not { } model || !_state.CanEditSelected(model) || _chrome.Playing)
        {
            return;
        }

        (ImmutableArray<HexCell> hexes, BuildTabState state) = _state.TakeSelected();
        _state = state;
        _map.FocusOn(hexes[0]);
        _chrome.Builds.OpenListed(hexes);
        Redraw();
    }
}
