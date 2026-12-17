using AgentWars.Core.Commanders;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Sessions;

/// <summary>A led seat whose evaluation is stored and whose consultation is not yet opened.</summary>
/// <remarks>
/// <para>Purpose: Holds what the seat needs between the talks and the opening of its consultation.</para>
/// <para>When to use: Made by <see cref="Start"/>, used by the opening.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="Led">The commander that leads it.</param>
/// <param name="Decision">What the policy decided.</param>
/// <param name="Attempt">The number of the seat's attempt, which its answer must carry to be accepted.</param>
/// <param name="Token">Cancels the attempt when the seat is stopped or restarted.</param>
internal sealed record WaitingConsultation(SeatId Seat, ModelSeat Led, ConsultDecision Decision, int Attempt, CancellationToken Token)
{
/// <summary>Runs a seat's talk and ends it when the seat is cancelled.</summary>
/// <remarks>
/// <para>Purpose: The round must not stay open for up to 75 seconds because one seat was stopped, also when the call ignores its token.</para>
/// <para>When to use: As the function of the seat's talk job.</para>
/// <para>Expected outcome: The talk's result, or a silent result when the seat's attempt was cancelled first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="map">The map.</param>
/// <param name="snapshot">The state the talk reads.</param>
/// <param name="round">The round's token.</param>
public async Task<TalkResult> TalkUntilCancelledAsync(GameMap map, MatchState snapshot, CancellationToken round)
{
    using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(round, Token);
    CancellationToken token = linked.Token;
    Task<TalkResult> talk = Task.Run(() => Led.Commander.TalkAsync(map, snapshot, Seat, token), CancellationToken.None);
    Task cancelled = Task.Delay(Timeout.Infinite, Token);
    if (await Task.WhenAny(talk, cancelled).ConfigureAwait(false) == talk)
    {
        return await talk.ConfigureAwait(false);
    }

    await linked.CancelAsync().ConfigureAwait(false);
    return TalkResult.Silent(TalkSilence.Cancelled);
}
}
