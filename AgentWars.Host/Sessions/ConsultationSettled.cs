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
}
