using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Play;

/// <summary>What the automatic Ready asks of the match screen around it.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="AutomaticReadyHost"/> apart from the match screen, so the host gathers facts and presses without knowing the screen.</para>
/// <para>When to use: Made once by the match.</para>
/// <para>Expected outcome: Plain delegates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MatchOver">Whether the match ended or the connection closed.</param>
/// <param name="Busy">Whether a battle is active or waits, a view is held or the world map plays something.</param>
/// <param name="Ready">The state of the Ready button, or null before the first view.</param>
/// <param name="CommandersWait">Whether the commanders wait for Start.</param>
/// <param name="Press">Presses Ready for the turn, through the same method as a click.</param>
/// <param name="Toast">Shows a toast.</param>
internal sealed record AutomaticReadySources(Func<bool> MatchOver, Func<bool> Busy, Func<ReadyState?> Ready, Func<bool> CommandersWait, Action<int> Press, Action<string> Toast)
{
    /// <summary>Whether a battle offer is open.</summary>
    /// <remarks>
    /// <para>Purpose: A press must not answer the list on the player's behalf.</para>
    /// <para>When to use: Set by the match.</para>
    /// <para>Expected outcome: Null means never.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? OfferOpen { get; init; }
}

/// <summary>Presses Ready for the player after a battle that the player fought.</summary>
/// <remarks>
/// <para>Purpose: The reference presses Ready when the player leaves a battle. The host lets AI sides plan only after the battle, so the press is armed when the battle closes and made when the button unlocks. The rule is <see cref="AutomaticReady"/>.</para>
/// <para>When to use: One for a match, owned by <see cref="MatchBattles"/>.</para>
/// <para>Expected outcome: At most one press for each armed battle, and none when the player took over.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="sources">What the host asks of the screen.</param>
internal sealed class AutomaticReadyHost(AutomaticReadySources sources)
{
    /// <summary>The toast of the reference for AI sides that still plan.</summary>
    public const string Planning = "AI planning is still running. Ready will unlock when it finishes.";

    private readonly AutomaticReadyArm _arm = new();

    private int? _shownTurn;

    private int _lastShown;

    private bool _shownSinceArm;

    private int _newestTurn;

    private bool _seatLost = true;

    private bool _takenOver;

    /// <summary>Arms a press after a battle that the player fought closed.</summary>
    /// <remarks>
    /// <para>Purpose: The world map is back and Ready should follow.</para>
    /// <para>When to use: When such a battle closes.</para>
    /// <para>Expected outcome: Armed, with the first view after the battle not yet shown and nothing taken over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Arm()
    {
        _arm.Arm();
        _shownTurn = null;
        _shownSinceArm = false;
        _takenOver = false;
    }

    /// <summary>Notes that the player did something of their own.</summary>
    /// <remarks>
    /// <para>Purpose: A player who took over is left alone.</para>
    /// <para>When to use: When a request of the player is sent, or a gesture or a cancel button gives an order.</para>
    /// <para>Expected outcome: The armed press is dropped when it next runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TakeOver() => _takenOver = true;

    /// <summary>Notes the turn of a view that arrived.</summary>
    /// <remarks>
    /// <para>Purpose: A newer turn than the one shown means the turn has moved on.</para>
    /// <para>When to use: When a world view arrives, before it is shown.</para>
    /// <para>Expected outcome: The newest turn is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn of the view.</param>
    public void NoteArrived(int turn) => _newestTurn = turn;

    /// <summary>Notes the view that is shown now.</summary>
    /// <remarks>
    /// <para>Purpose: The first view after the battle fixes the turn that the press belongs to, and tells whether the seat is still the player's.</para>
    /// <para>When to use: Each time a world view is shown.</para>
    /// <para>Expected outcome: The shown turn is set once while armed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The player's seat, or null.</param>
    /// <param name="observing">Whether the client observes.</param>
    public void NoteShown(MatchView view, AgentWars.Core.Seats.SeatId? viewer, bool observing)
    {
        _seatLost = observing || viewer is not { } seat || view.Seats.FirstOrDefault(row => row.Id == seat)?.Knockout is not null;
        _newestTurn = Math.Max(_newestTurn, view.TurnNumber);
        _lastShown = view.TurnNumber;
        _shownSinceArm |= _arm.IsArmed;
    }

    /// <summary>Decides and acts for this frame.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the facts, asks the rule and presses or tells.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Nothing while not armed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Process()
    {
        if (!_arm.IsArmed)
        {
            return;
        }

        bool busy = sources.Busy();
        if (_shownTurn is null && _shownSinceArm && !busy)
        {
            _shownTurn = _lastShown;
        }

        ReadyState? ready = sources.Ready();
        var input = new AutomaticReadyInput
        {
            MatchEnded = sources.MatchOver(),
            SeatLost = _seatLost,
            Busy = busy,
            ShownTurn = _shownTurn,
            CurrentTurn = _newestTurn,
            AlreadyReady = ready is { Mode: ReadyMode.Unready },
            TakenOver = _takenOver,
            ButtonPressable = ready is { IsEnabled: true, Press: ReadyPress.SendReady or ReadyPress.NextTurn },
            CommandersWait = sources.CommandersWait(),
            OfferOpen = sources.OfferOpen?.Invoke() == true,
        };
        switch (_arm.Step(input))
        {
            case AutomaticReadyStep.Press:
                sources.Press(_newestTurn);
                break;
            case AutomaticReadyStep.TellAndWait:
                sources.Toast(Planning);
                break;
            default:
                break;
        }
    }
}
