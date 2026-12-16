using AgentWars.Core.Commanders;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>A consultation that finished, was abandoned or was not needed.</summary>
/// <remarks>
/// <para>Purpose: Brings a commander's plan back to the session's loop, so only the loop changes the match.</para>
/// <para>When to use: Posted by <see cref="AiConsultations"/>.</para>
/// <para>Expected outcome: A scripted seat carries a <see cref="Plan"/>. A model-led seat carries a <see cref="Model"/> plan.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat.</param>
/// <param name="TurnNumber">The turn the consultation was for.</param>
/// <param name="Plan">The plan of a scripted seat.</param>
internal sealed record ConsultationSettled(SeatId Seat, int TurnNumber, CommanderPlan Plan) : SessionEvent
{
    /// <summary>The plan of a model-led seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the loop to apply the seat's part of the consultation.</para>
    /// <para>When to use: Read it before <see cref="Plan"/>.</para>
    /// <para>Expected outcome: Null for a scripted seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ModelPlan? Model { get; init; }

    /// <summary>The attempt that this answer belongs to.</summary>
    /// <remarks>
    /// <para>Purpose: A cancelled attempt may still answer later. The loop drops an answer whose number is not the seat's current one.</para>
    /// <para>When to use: Read by the session loop.</para>
    /// <para>Expected outcome: 0 for a scripted commander, which is never cancelled, and for the stand-in plan of a seat that was stopped, which always counts. A model's answer carries the number of its attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Attempt { get; init; }

    /// <summary>The round of consultations that a scripted commander's answer was made in.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted answer has no attempt, so a planning-time battle could not tell one made before it from one made after it. Each start of the consultations is a new round.</para>
    /// <para>When to use: Read by the session loop. Set only for a scripted commander's answer.</para>
    /// <para>Expected outcome: Null for a model's answer and a stand-in plan, which are checked by attempt. A number for a scripted answer, which counts only in the round that is current.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Round { get; init; }
}
