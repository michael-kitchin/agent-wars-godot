using AgentWars.Core.Battles;
using AgentWars.Core.Commanders;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>A battle consultation that finished, failed or ran out of time.</summary>
/// <remarks>
/// <para>Purpose: Brings a model-led party's plan for one beat back to the session's loop, so only the loop changes the match.</para>
/// <para>When to use: Posted by <see cref="BattleConsultations"/>.</para>
/// <para>Expected outcome: One event for each consultation that was started and not stopped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that was consulted.</param>
/// <param name="Battle">The battle the consultation was for.</param>
/// <param name="Beat">The beat the consultation was for.</param>
/// <param name="Plan">What the consultation gave. A failed or timed-out one holds no orders.</param>
internal sealed record BattleConsultationSettled(SeatId Seat, BattleId Battle, int Beat, BattleModelPlan Plan) : SessionEvent;
