using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>The state, the clock and the automatic press of the Ready button.</summary>
/// <remarks>
/// <para>Purpose: Holds what <see cref="MatchChrome"/> kept for the button: the state as last drawn, the seconds since the last view (the tick that redraws once a second), the whole second last shown and the turn that the automatic press last asked for. While a battle is on screen, <see cref="Battle"/> gives the state instead, the automatic press for the turn stays quiet and the map takes no input.</para>
/// <para>When to use: One for each match chrome. The chrome calls <see cref="Resolve"/> whenever it redraws and <see cref="Advance"/> each frame.</para>
/// <para>Expected outcome: With no battle on screen, the same state and presses that the chrome had before it was moved here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ReadyControl
{
    /// <summary>The turn that the automatic advance last asked for.</summary>
    private int _askedTurn;

    /// <summary>Seconds since the last view.</summary>
    private double _waited;

    /// <summary>The whole second that the panels last showed.</summary>
    private int _shown = -1;

    /// <summary>Gives the battle's Ready state while a battle is on screen, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the battle host take the button over without the chrome knowing about battles.</para>
    /// <para>When to use: Set by the battle wiring.</para>
    /// <para>Expected outcome: Null when no battle is on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<ReadyState?>? Battle { get; set; }

    /// <summary>The state of the button as last resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The automatic press reads it.</para>
    /// <para>When to use: After <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: Null before the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReadyState? State { get; private set; }

    /// <summary>Tells whether a battle is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome keeps map input off while the battle shows.</para>
    /// <para>When to use: When the chrome redraws.</para>
    /// <para>Expected outcome: True when <see cref="Battle"/> gives a state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle => Battle?.Invoke() is not null;

    /// <summary>Tells whether a new whole second has begun since the state was resolved.</summary>
    /// <remarks>
    /// <para>Purpose: The button's time updates once a second.</para>
    /// <para>When to use: Each frame, after <see cref="Advance"/>.</para>
    /// <para>Expected outcome: True once for each whole second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SecondChanged => (int)_waited != _shown;

    /// <summary>The whole second that the state was last resolved for.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a redraw apart from the next one.</para>
    /// <para>When to use: After <see cref="Resolve"/>.</para>
    /// <para>Expected outcome: A whole number of seconds, or -1 before the first resolve.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Shown => _shown;

    /// <summary>Notes the whole second that the panels show now.</summary>
    /// <remarks>
    /// <para>Purpose: Stops <see cref="SecondChanged"/> until the next whole second, also when there is no view to resolve.</para>
    /// <para>When to use: At the start of each redraw and each tick.</para>
    /// <para>Expected outcome: <see cref="Shown"/> is the whole seconds waited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Touch() => _shown = (int)_waited;

    /// <summary>Counts the time since the last view.</summary>
    /// <remarks>
    /// <para>Purpose: The tick that redraws the button once a second.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: The time grows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Advance(double delta) => _waited += delta;

    /// <summary>Starts the clock again, because a new view arrived.</summary>
    /// <remarks>
    /// <para>Purpose: A new view starts a new tick.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: The time is 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Restart() => _waited = 0.0;

    /// <summary>Works out the state of the button.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's state while one is on screen, and otherwise the world map's from the seats' readiness.</para>
    /// <para>When to use: Whenever the chrome redraws or a second passes.</para>
    /// <para>Expected outcome: The state, also kept in <see cref="State"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="readiness">The readiness of each seat.</param>
    /// <param name="viewer">The seat that plays, or null for an observer.</param>
    /// <param name="playing">Whether a playback runs.</param>
    /// <param name="playingTurn">The turn of the playback.</param>
    /// <param name="planning">The commanders that are planning now.</param>
    public ReadyState Resolve(ImmutableArray<SeatReadiness> readiness, SeatId? viewer, PlanningClock planning, bool playing, int playingTurn)
    {
        Touch();
        State = Battle?.Invoke() ?? MatchReadiness.StateOf(readiness, viewer, planning, playing, playingTurn);
        return State;
    }

    /// <summary>Tells whether the automatic advance should press Ready for the turn now, and remembers that it did.</summary>
    /// <remarks>
    /// <para>Purpose: Starts the next turn when every commander is ready, once for each turn. It is quiet while a battle is on screen.</para>
    /// <para>When to use: Each frame, for an observer.</para>
    /// <para>Expected outcome: True once for each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ticked">Whether the checkbox is on and not held.</param>
    /// <param name="turn">The turn on screen.</param>
    public bool ShouldPressTurn(bool ticked, int turn)
    {
        if (State is not { } state || InBattle || !AutoAdvance.ShouldPress(state, ticked, turn, _askedTurn))
        {
            return false;
        }

        _askedTurn = turn;
        return true;
    }
}
