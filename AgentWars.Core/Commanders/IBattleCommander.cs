using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;

namespace AgentWars.Core.Commanders;

/// <summary>A commander that can play a battle beat.</summary>
/// <remarks>
/// <para>Purpose: Lets the host that runs a battle ask a seat's commander for a beat's orders and for what it says to the other commander, without knowing whether a model or a script leads the seat.</para>
/// <para>When to use: Once for each consulted seat and beat, with a state that holds the battle.</para>
/// <para>Expected outcome: The beat's plan and the talk's result.</para>
/// <para>Exceptions: None for a failed call. A canceled token throws an operation canceled exception.</para>
/// </remarks>
public interface IBattleCommander
{
    /// <summary>Plans one beat.</summary>
    /// <remarks>
    /// <para>Purpose: Gets the seat's orders for the battle's next beat.</para>
    /// <para>When to use: After the talk of the beat has settled.</para>
    /// <para>Expected outcome: The plan.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that is consulted.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Cancels the consultation.</param>
    Task<BattleModelPlan> PlanBeatAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken);

    /// <summary>Lets the commander talk to the other commander of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Writes the battle's talk prompt for the seat and sends one talk request.</para>
    /// <para>When to use: Once for each talking seat in a beat's talk round.</para>
    /// <para>Expected outcome: What the talk gave. A commander that cannot talk is silent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state, with the battle in it.</param>
    /// <param name="seat">The seat that talks.</param>
    /// <param name="input">The seat's notes of the earlier beats.</param>
    /// <param name="cancellationToken">Stops the talk.</param>
    Task<TalkResult> TalkInBattleAsync(GameMap map, MatchState state, SeatId seat, BattleConsultInput input, CancellationToken cancellationToken);
}
