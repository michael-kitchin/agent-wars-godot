using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>The interface that stands over a match: top bar, console and toast.</summary>
/// <remarks>
/// <para>Purpose: Turns a view and the seats' statuses into the presentation models of the panels and shows them. It raises <see cref="ReadyChosen"/> when the Ready button is clicked and sends nothing itself.</para>
/// <para>When to use: The game client adds one when a match starts and calls <see cref="Update"/> with each view.</para>
/// <para>Expected outcome: The bar, the folded console and the toast over the map. Clicks on a panel stop there.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchChrome : Control
{
    /// <summary>The top bar.</summary>
    private readonly TopBar _bar = new() { Name = "TopBar" };

    /// <summary>The console.</summary>
    private readonly ConsoleFrame _console = new() { Name = "Console" };

    /// <summary>The toast.</summary>
    private readonly MapToast _toast = new() { Name = "Toast" };

    /// <summary>The map of the match.</summary>
    private GameMap? _map;

    /// <summary>The view on screen.</summary>
    private MatchView? _view;

    /// <summary>The statuses on screen.</summary>
    private ImmutableArray<SeatStatus> _seats = [];

    /// <summary>The viewer, or null when every side is watched.</summary>
    private SeatId? _viewer;

    /// <summary>Seconds since the last view.</summary>
    private double _waited;

    /// <summary>The whole second that the panels last showed.</summary>
    private int _shown = -1;

    /// <summary>Raised when the Ready button is clicked.</summary>
    /// <remarks>
    /// <para>Purpose: The game client sends the request.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the press and the turn that the view shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReadyPress, int>? ReadyChosen;

    /// <summary>Lays the interface out and connects the button.</summary>
    /// <remarks>
    /// <para>Purpose: The root ignores the mouse, so only the panels take clicks, and the camera sees all the rest.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The three parts in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_bar);
        AddChild(_console);
        AddChild(_toast);
        _toast.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
        _toast.OffsetTop = 84f;
        _bar.ReadyControl.PressedWith += press =>
        {
            if (_view is not null)
            {
                ReadyChosen?.Invoke(press, _view.TurnNumber);
            }
        };
    }

    /// <summary>Counts the seconds that a time on screen runs.</summary>
    /// <remarks>
    /// <para>Purpose: The Ready button's time updates once a second.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The panels are redrawn when a new whole second begins.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        _waited += delta;
        if ((int)_waited != _shown)
        {
            Redraw();
        }
    }

    /// <summary>Shows a view.</summary>
    /// <remarks>
    /// <para>Purpose: Remembers the view, resets the waiting time and redraws.</para>
    /// <para>When to use: When a view arrives, with the statuses it came with.</para>
    /// <para>Expected outcome: The bar and console show the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="view">The view.</param>
    /// <param name="seats">The public status of every seat.</param>
    /// <param name="viewer">The viewer, or null for every side.</param>
    public void Update(GameMap map, MatchView view, ImmutableArray<SeatStatus> seats, SeatId? viewer)
    {
        _map = map;
        _view = view;
        _seats = seats;
        _viewer = viewer;
        _waited = 0.0;
        Redraw();
    }

    /// <summary>Shows a message on the toast.</summary>
    /// <remarks>
    /// <para>Purpose: A refused request shows its text.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: The toast shows the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The sentence.</param>
    public void Toast(string message) => _toast.Show(message);

    /// <summary>Builds the models and draws them.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the host's statuses to the presentation's readiness records, so the models never see a host type.</para>
    /// <para>When to use: After a view, and once a second.</para>
    /// <para>Expected outcome: The panels match the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Redraw()
    {
        _shown = (int)_waited;
        if (_map is null || _view is null)
        {
            return;
        }

        ImmutableArray<SeatReadiness> readiness =
        [
            .. _seats.Select(status => new SeatReadiness(status.Seat, status.Kind, status.Phase == SeatPhase.Ready, _view.Seats.Any(summary => summary.Id == status.Seat && summary.Knockout is not null))),
        ];
        int wait = _shown;
        _bar.Show(TopBarModel.Create(_map, _view, readiness, _viewer, wait), ReadyState.Of(new ReadyInput { Seats = readiness, Viewer = _viewer, AiWaitSeconds = wait }));
        ImmutableArray<SeatReadiness> active = [.. readiness.Where(seat => !seat.IsKnockedOut && seat.Seat != _viewer)];
        _console.Show(_viewer is null, 0, _view.TurnNumber, active.Count(seat => seat.IsReady), active.Length);
    }
}
