using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Playback;

/// <summary>What the skip rule needs to know about one waiting view.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="WaitingViews"/> decide without knowing the Godot type that carries a view.</para>
/// <para>When to use: Made by the playback queue for each pair of waiting views it compares.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record WaitingViewFacts
{
    /// <summary>The turn of the view.</summary>
    public required int Turn { get; init; }

    /// <summary>The seat that the view is for, or null for every side.</summary>
    public required SeatId? Viewer { get; init; }

    /// <summary>Whether the client observes.</summary>
    public required bool Observing { get; init; }

    /// <summary>The phase of the turn.</summary>
    public required MatchPhase Phase { get; init; }

    /// <summary>Whether the view carries a turn playback.</summary>
    public required bool HasPlayback { get; init; }

    /// <summary>Whether the view carries sight lines or lost hexes.</summary>
    public required bool HasMarks { get; init; }

    /// <summary>Whether the view is of a finished match.</summary>
    public required bool IsResult { get; init; }
}

/// <summary>Says whether a waiting view can be passed over for the one behind it.</summary>
/// <remarks>
/// <para>Purpose: An edit of many hexes brings many views of the same moment at once, and showing each redraws the whole screen though only the last is seen.</para>
/// <para>When to use: By the playback queue, for the oldest waiting view and the one behind it.</para>
/// <para>Expected outcome: True only when the newer view says everything that the older one would have shown once.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> when a view is null.</para>
/// </remarks>
public static class WaitingViews
{
    /// <summary>Tells whether the older view can be skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Each condition keeps something that is shown once. A playback plays from the board shown before it, so the view before a playback is shown and a playback always plays. Sight lines and lost hexes start a playback and are shown once. A result ends the match. A change of phase changes what the chrome offers, and another turn, viewer or observing state is another picture.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: True for two views of one turn, viewer, observing state and phase, where neither has a playback or a result and the older has no marks. Births and reports are not tested: every view carries the births of all its units, and an observer's view every seat's last report, so a newer view of the same turn brings the same facts.</para>
    /// <para>Exceptions: See the class.</para>
    /// </remarks>
    /// <param name="older">The view that waits longest.</param>
    /// <param name="newer">The view behind it.</param>
    public static bool CanSkip(WaitingViewFacts older, WaitingViewFacts newer)
    {
        ArgumentNullException.ThrowIfNull(older);
        ArgumentNullException.ThrowIfNull(newer);
        return older.Turn == newer.Turn
            && older.Viewer == newer.Viewer
            && older.Observing == newer.Observing
            && older.Phase == newer.Phase
            && !older.HasPlayback
            && !older.HasMarks
            && !older.IsResult
            && !newer.HasPlayback
            && !newer.IsResult;
    }
}
