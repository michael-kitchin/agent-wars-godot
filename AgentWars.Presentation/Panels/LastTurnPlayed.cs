using AgentWars.Core.Views;

namespace AgentWars.Presentation.Panels;

/// <summary>Names the last turn that a match played.</summary>
/// <remarks>
/// <para>Purpose: <see cref="MatchView.TurnNumber"/> is moved on by the resolution that ends a match (<c>TurnLifecycle.FinishTurn</c> stores the knockouts on the turn that was played and then adds one), so a finished match's number names a turn that was never played. A match that a person ended is not resolved, so its number was not moved on. Electron stores the number the same way, so the same rule gives the right turn for a recording.</para>
/// <para>When to use: By the result text and the top bar, and nowhere else. The weather, the hex tooltips and the selection panel keep the number of the turn after (the user's decision), and the host's number stays, because saving and the clocks read it.</para>
/// <para>Expected outcome: The turn number to write for a view: the number itself for a match with no result or one that a person ended, and one less (and at least 1) for any other result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LastTurnPlayed
{
    /// <summary>Gives the last turn played for a view.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Whenever a finished match names a turn.</para>
    /// <para>Expected outcome: A turn number of 1 or more.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null view.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public static int Of(MatchView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return view.Result is { Reason: not AgentWars.Core.Outcomes.GameEndReason.EndedByHuman } ? Math.Max(1, view.TurnNumber - 1) : view.TurnNumber;
    }
}
