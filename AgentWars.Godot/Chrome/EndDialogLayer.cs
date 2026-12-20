using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Holds the knocked-out and stopped dialogs and opens the right one.</summary>
/// <remarks>
/// <para>Purpose: A seat that is out is told after the turn's playback, and a finished match is announced. A match that ends in the same turn shows only its own dialog, and each dialog opens once.</para>
/// <para>When to use: The match chrome owns one. The client calls <see cref="Show"/> after each view is shown for good.</para>
/// <para>Expected outcome: Hidden until a view calls for a dialog.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class EndDialogLayer : Control
{
    /// <summary>The dialog for a seat that is out.</summary>
    private readonly KnockedOutDialog _knockedOut = new() { Name = "KnockedOut" };

    /// <summary>The dialog of a match that ended in an error.</summary>
    private readonly MatchStoppedDialog _stopped = new() { Name = "MatchStopped" };

    /// <summary>The dialog that was opened last.</summary>
    private EndDialog _shown;

    /// <summary>Gives the window that says how a battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the battle's result with the other end dialogs, so every host that waits for a dialog to close waits for it too.</para>
    /// <para>When to use: By the battle host.</para>
    /// <para>Expected outcome: A hidden window until the host asks it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battles.BattleResultDialog BattleResult { get; } = new();

    /// <summary>The Tactical Battles list.</summary>
    /// <remarks>
    /// <para>Purpose: Lives with the other end dialogs, so "New game" and "Charts" are disabled while it is open.</para>
    /// <para>When to use: Read by the battle host.</para>
    /// <para>Expected outcome: The same dialog for the whole match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Battles.BattleListDialog BattleList { get; } = new();

    /// <summary>Whether any end dialog is open.</summary>
    /// <remarks>
    /// <para>Purpose: The chat panel hides while the knocked-out or stopped dialog shows.</para>
    /// <para>When to use: Read each frame.</para>
    /// <para>Expected outcome: True while one of them is visible.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => _knockedOut.Visible || _stopped.Visible || BattleResult.Visible || BattleList.Visible;

    /// <summary>Raised by Watch the rest.</summary>
    /// <remarks>
    /// <para>Purpose: The client observes every side, with the automatic advance on.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? WatchRequested;

    /// <summary>Raised by Leave and by New game.</summary>
    /// <remarks>
    /// <para>Purpose: The client frees the match and returns to the new-game screen.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? LeaveRequested;

    /// <summary>Raised when the stopped dialog's Try again is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Passes the press on to the match.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised after the dialog closed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? RetryRequested;

    /// <summary>Opens the dialog of a match that stopped because of an error.</summary>
    /// <remarks>
    /// <para>Purpose: The player needs a way back to the new-game screen without restarting the program.</para>
    /// <para>When to use: When the host ends the connection before the match is over.</para>
    /// <para>Expected outcome: The dialog is open, over any other end dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The host's reason for ending the connection, or null for the usual sentence about an error.</param>
    public void ShowStopped(string? reason = null)
    {
        _stopped.SetReason(reason);
        OpenStopped();
    }

    /// <summary>Shows why a joined player's connection ended, with Leave match and sometimes Try again.</summary>
    /// <remarks>
    /// <para>Purpose: A removed, cut-off or let-go player must read what happened and have a way out.</para>
    /// <para>When to use: When the connection ended for good before the match was over.</para>
    /// <para>Expected outcome: The stopped dialog opens with the view's words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The words.</param>
    public void ShowStopped(AgentWars.Presentation.Players.ConnectionEndView view)
    {
        _stopped.SetEnd(view);
        OpenStopped();
    }

    private void OpenStopped()
    {
        _knockedOut.Close();

        // A list that waits for an answer has no host to answer any more.
        BattleList.Close();
        _stopped.Open();
    }

    /// <summary>Adds the two dialogs.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the dialogs' choices to this layer's events.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: Two hidden dialogs over the interface.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_knockedOut);
        AddChild(_stopped);
        AddChild(BattleResult);
        AddChild(BattleList);
        _knockedOut.WatchRequested += () => WatchRequested?.Invoke();
        _knockedOut.LeaveRequested += () => LeaveRequested?.Invoke();
        _stopped.LeaveRequested += () => LeaveRequested?.Invoke();
        _stopped.RetryRequested += () => RetryRequested?.Invoke();
    }

    /// <summary>Opens the dialog that a view calls for, once.</summary>
    /// <remarks>
    /// <para>Purpose: Decides with <see cref="EndDialogs.Which"/> and words the dialog with the map's side names.</para>
    /// <para>When to use: After a view has been shown for good.</para>
    /// <para>Expected outcome: A dialog opens the first time a view calls for it, and the result is true that time only. A finished match opens no dialog, because the new-game screen shows its result, but it still counts as shown once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="view">The view that is shown.</param>
    /// <param name="viewer">The seat that plays, or null while observing.</param>
    public bool Show(GameMap map, MatchView view, SeatId? viewer)
    {
        EndDialog which = EndDialogs.Which(view, viewer);
        if (which == EndDialog.None || which == _shown)
        {
            return false;
        }

        _shown = which;
        if (which == EndDialog.MatchOver)
        {
            _knockedOut.Close();
        }
        else if (viewer is { } seat)
        {
            _knockedOut.Show(EndDialogs.KnockedOut(map, view, seat));
        }

        return true;
    }
}
