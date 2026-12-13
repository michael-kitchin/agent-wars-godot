using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Godot.Play;

/// <summary>Plays each resolved turn on the map and then shows the view that follows it.</summary>
/// <remarks>
/// <para>Purpose: Views reach the screen only through this queue, in the order they arrived. A view whose turn has something to show is held back while the turn plays on the map from the board on the screen, and shown when the playback ends. A view with nothing to show, or for another viewer than the board on the screen, is shown at once.</para>
/// <para>When to use: The game client adds each view with <see cref="Enqueue"/> and calls <see cref="Process"/> every frame.</para>
/// <para>Expected outcome: The map's coins, lines and the chips move through the stages of <see cref="PlaybackScript"/>. The runner decides nothing about them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PlaybackRunner
{
    /// <summary>A view that waits to be shown.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what the client needs to show a view once its playback is over.</para>
    /// <para>When to use: Made by the client for each arriving view.</para>
    /// <para>Expected outcome: An immutable value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Board">The board of the view.</param>
    /// <param name="View">The view.</param>
    /// <param name="Seats">The seats' status for this view.</param>
    /// <param name="Viewer">The viewer, or null for every side.</param>
    /// <param name="Playback">What happened in the turn before, or null.</param>
    internal sealed record PendingView(MapBoard Board, MatchView View, ImmutableArray<SeatStatus> Seats, SeatId? Viewer, TurnPlayback? Playback);

    /// <summary>The views that wait, oldest first.</summary>
    private readonly Queue<PendingView> _waiting = new();

    /// <summary>The map that draws the moments.</summary>
    private readonly MatchMap _map;

    /// <summary>The layer for dice chips.</summary>
    private readonly DiceChipLayer _chips;

    /// <summary>Shows a view for good.</summary>
    private readonly Action<PendingView> _show;

    /// <summary>Tells the chrome that a playback began or ended, with the turn that plays.</summary>
    private readonly Action<bool, int> _changed;

    /// <summary>The board on the screen, or null before the first view.</summary>
    private MapBoard? _onScreen;

    /// <summary>The playback that is running, or null.</summary>
    private PlaybackScript? _script;

    /// <summary>The view that follows the running playback.</summary>
    private PendingView? _next;

    /// <summary>The time into the running playback, in milliseconds.</summary>
    private double _elapsedMs;

    /// <summary>Creates a runner.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the queue to the map, the chip layer and what shows a view.</para>
    /// <para>When to use: Once, with the match's map.</para>
    /// <para>Expected outcome: An idle runner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match map.</param>
    /// <param name="chips">The dice chip layer.</param>
    /// <param name="show">Shows a view for good.</param>
    /// <param name="changed">Called with true and the turn when a playback starts, and with false when it ends.</param>
    public PlaybackRunner(MatchMap map, DiceChipLayer chips, Action<PendingView> show, Action<bool, int> changed)
    {
        _map = map;
        _chips = chips;
        _show = show;
        _changed = changed;
    }

    /// <summary>Tells whether a playback is on the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Ready, selection and orders are off meanwhile.</para>
    /// <para>When to use: By the client and the chrome.</para>
    /// <para>Expected outcome: True from the start of a playback until its view is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsRunning => _script is not null;

    /// <summary>Adds a view to the end of the queue.</summary>
    /// <remarks>
    /// <para>Purpose: Updates that arrive during a playback wait in order.</para>
    /// <para>When to use: For every view or finished match that arrives.</para>
    /// <para>Expected outcome: The view is shown after the ones before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public void Enqueue(PendingView view) => _waiting.Enqueue(view);

    /// <summary>Advances the playback by a frame, and starts the next view when idle.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the timeline and hands each moment to the layers.</para>
    /// <para>When to use: Every frame, from the client's process.</para>
    /// <para>Expected outcome: A running playback shows its moment. A finished one is cleared and its view shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Process(double delta)
    {
        while (_script is null && _waiting.TryDequeue(out PendingView? pending))
        {
            Begin(pending);
        }

        if (_script is null || _next is null)
        {
            return;
        }

        _elapsedMs += delta * 1000.0;
        PlaybackMoment moment = _script.At(_elapsedMs);
        if (!moment.IsFinished)
        {
            _map.ShowMoment(_onScreen!, moment);
            _chips.Show(moment.Chips, _map.ScreenOf, _map.IsMirrored);
            return;
        }

        PendingView finished = _next;
        _script = null;
        _next = null;
        _map.EndPlayback();
        _chips.Clear();
        Show(finished);
        _changed(false, finished.View.TurnNumber);
    }

    /// <summary>Starts a playback, or shows the view at once.</summary>
    /// <remarks>
    /// <para>Purpose: A view starts a playback when it has one with something to show, and the board on the screen is for the same viewer.</para>
    /// <para>When to use: By <see cref="Process"/> when idle.</para>
    /// <para>Expected outcome: A running playback, or a shown view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="pending">The next view.</param>
    private void Begin(PendingView pending)
    {
        if (pending.Playback is { } playback && _onScreen is { } before && before.Viewer == pending.Viewer)
        {
            PlaybackScript script = PlaybackScript.Create(before, pending.Board, playback);
            if (script.HasContent)
            {
                _script = script;
                _next = pending;
                _elapsedMs = 0.0;
                _changed(true, playback.TurnNumber);
                return;
            }
        }

        Show(pending);
    }

    /// <summary>Shows a view and remembers its board.</summary>
    /// <remarks>
    /// <para>Purpose: The board on the screen is where the next playback starts.</para>
    /// <para>When to use: When a view is shown for good.</para>
    /// <para>Expected outcome: The view is on the map and in the chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    private void Show(PendingView view)
    {
        _onScreen = view.Board;
        _show(view);
    }
}
