using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Godot.Play;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles;

namespace AgentWars.Godot.Battles;

/// <summary>Keeps the views and the report of a turn until a battle has closed.</summary>
/// <remarks>
/// <para>Purpose: A turn's view, its Reports entry and its toast, and a match result, must not open over a battle. Electron holds the whole update of the turn, and so does this.</para>
/// <para>When to use: One for each match, used by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: Held views come back in order, and a held report is filed before them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The match's map.</param>
/// <param name="release">Gives a view back to the playback queue.</param>
/// <param name="reports">Gives the match's reports, or null once they are freed.</param>
internal sealed class BattleHolds(GameMap map, Action<PlaybackRunner.PendingView> release, Func<MatchReports?> reports)
{
    /// <summary>The views that wait.</summary>
    private readonly HeldViews<PlaybackRunner.PendingView> _views = new(Facts);

    /// <summary>The report that waits.</summary>
    private readonly HeldReports _reports = new();

    /// <summary>Keeps a view.</summary>
    /// <remarks>
    /// <para>Purpose: See <see cref="HeldViews{T}.Add"/>, which replaces a plain view of the same turn and viewer.</para>
    /// <para>When to use: For each view that arrives while a battle is active.</para>
    /// <para>Expected outcome: The view waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public void Add(PlaybackRunner.PendingView view) => _views.Add(view);

    /// <summary>Keeps a shown turn's report when one of its seats is in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The Reports entry and the toast of that turn wait for the battle's end.</para>
    /// <para>When to use: Before a shown view's report is made.</para>
    /// <para>Expected outcome: True when the report is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that is shown.</param>
    public bool HoldReport(PlaybackRunner.PendingView view)
    {
        if (!view.Seats.Any(seat => seat.Phase == SeatPhase.InBattle))
        {
            return false;
        }

        SeatId? player = view.Board.IsObserving ? null : view.Viewer;
        _reports.Hold(map, view.View, player, view.Playback, view.Reports);
        return true;
    }

    /// <summary>Gives back what was kept.</summary>
    /// <remarks>
    /// <para>Purpose: The battle has closed. The report is filed first, unless the next battle already runs, and then the views go back to the queue in order.</para>
    /// <para>When to use: When a battle closes.</para>
    /// <para>Expected outcome: Nothing is held afterward, except a report that waits for the next battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="nextBattleRuns">Whether a seat of the newest view is in a battle.</param>
    public void Release(bool nextBattleRuns)
    {
        if (!nextBattleRuns && reports() is { } held)
        {
            _reports.Release(held);
        }

        DrainViews();
    }

    /// <summary>Releases the views that are held, in their order.</summary>
    /// <remarks>
    /// <para>Purpose: While a battle waits for its turn, a view that passes must not overtake the ones before it.</para>
    /// <para>When to use: Before a view passes, and when the battle closes.</para>
    /// <para>Expected outcome: Every held view reaches the screen's queue, oldest first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void DrainViews()
    {
        foreach (PlaybackRunner.PendingView view in _views.Drain())
        {
            release(view);
        }
    }

    /// <summary>Gives the facts by which held views are compared.</summary>
    /// <param name="view">The view.</param>
    private static HeldFacts Facts(PlaybackRunner.PendingView view) =>
        new(view.View.TurnNumber, view.Viewer, view.Playback is null && view.Reports.IsDefaultOrEmpty && view.Births.IsDefaultOrEmpty, view.View.Result is not null);
}
