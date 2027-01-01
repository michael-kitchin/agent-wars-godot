using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Reports;

/// <summary>Sums up one step of a replay of the running match.</summary>
/// <remarks>
/// <para>Purpose: A player's step holds the player's own report in its view. A step of every side holds no report in the view, so it brings every seat's report beside it.</para>
/// <para>When to use: When a turn step of the replay lands.</para>
/// <para>Expected outcome: The step's summary, or null when the turn changed nothing or the step holds no report.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StepSummary
{
    /// <summary>Builds the summary of a step.</summary>
    /// <remarks>
    /// <para>Purpose: One choice between the seat's report and every side's.</para>
    /// <para>When to use: Once for each step.</para>
    /// <para>Expected outcome: The seat's summary when the view has a last turn, and the summary of every side otherwise.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="view">The step's view.</param>
    /// <param name="reports">Every seat's report of the turn, empty for a player's step.</param>
    /// <param name="context">What the summary needs to name things.</param>
    public static ReportText? Build(MatchView view, IReadOnlyList<TurnReport> reports, TurnSummaryContext context)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(context);
        return view.Own.LastTurn is { } report ? TurnSummary.Build(report, context) : ObserverTurnSummary.Build(reports, context);
    }
}
