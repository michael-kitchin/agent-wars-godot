using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;

namespace AgentWars.Core.Commanders;

/// <summary>A commander that waits and then follows <see cref="ScriptedPlay"/>. A stand-in for a model call.</summary>
/// <remarks>
/// <para>Purpose: Makes an AI seat take real time, so concurrent consultation and deadlines are exercised.</para>
/// <para>When to use: For AI seats in the console program and in tests.</para>
/// <para>Expected outcome: The scripted plan after the thinking time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="thinkingTime">How long the commander waits before answering.</param>
public sealed class ScriptedCommander(TimeSpan thinkingTime) : ICommander
{
    /// <summary>Waits for the thinking time, then chooses the scripted plan.</summary>
    /// <remarks>
    /// <para>Purpose: Implements <see cref="ICommander"/> for the scripted stand-in.</para>
    /// <para>When to use: Through <see cref="CommanderPool"/>.</para>
    /// <para>Expected outcome: The plan from <see cref="ScriptedPlay.Plan"/>.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="map">The match's map.</param>
    /// <param name="cancellationToken">Ends the wait early.</param>
    /// <exception cref="OperationCanceledException">The token was cancelled during the wait.</exception>
    public async Task<CommanderPlan> PlanAsync(MatchView view, GameMap map, CancellationToken cancellationToken)
    {
        GameLog.Debug("Scripted commander for {0} thinking for {1} ms", view.Seat, thinkingTime.TotalMilliseconds);
        await Task.Delay(thinkingTime, cancellationToken).ConfigureAwait(false);
        return ScriptedPlay.Plan(view, map);
    }
}
