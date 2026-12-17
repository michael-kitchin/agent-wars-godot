using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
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
public sealed class ScriptedCommander(TimeSpan thinkingTime) : ICommander, IBattleCommander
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

    /// <summary>Plans one beat of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted commander gives no orders in a battle. Its units fire through the beat's sweep, and it never sets exit, which the user chose.</para>
    /// <para>When to use: Once for each consulted seat and beat.</para>
    /// <para>Expected outcome: The empty plan, after the thinking time.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that is consulted.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Cancels the thinking.</param>
    public async Task<BattleModelPlan> PlanBeatAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken)
    {
        GameLog.Debug("Scripted commander for {0} plans a battle beat after {1} ms", seat, thinkingTime.TotalMilliseconds);
        await Task.Delay(thinkingTime, cancellationToken).ConfigureAwait(false);
        return new BattleModelPlan(BeatOrders.None, null);
    }

    /// <summary>Lets the commander talk in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted commander says nothing in a battle.</para>
    /// <para>When to use: Once for each talking seat in a beat's talk round.</para>
    /// <para>Expected outcome: A silent result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that talks.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Stops the talk.</param>
    public Task<TalkResult> TalkInBattleAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken) =>
        Task.FromResult(TalkResult.Silent(TalkSilence.Abstained));
}
