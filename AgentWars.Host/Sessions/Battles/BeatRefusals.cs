using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Tells a party that its committed beat was refused as the beat resolved.</summary>
/// <remarks>
/// <para>Purpose: The host checks each request when it arrives, but the rules can still refuse the beat as a whole when it resolves, and take the refused party's orders back. That party must learn why, or its Ready would unlock with no word.</para>
/// <para>When to use: By <see cref="TurnCycle"/>, after a beat was resolved and the views were sent.</para>
/// <para>Expected outcome: Only a human seat that had a plan before the beat and has none after it hears of the refusal. The other party hears nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class BeatRefusals
{
    /// <summary>Sends the refusal to the parties whose orders were taken back.</summary>
    /// <remarks>
    /// <para>Purpose: Sends <see cref="RejectionReason.InvalidOrders"/> with the rules' text.</para>
    /// <para>When to use: After the beat resolved. Nothing may change the state between the resolution and this call.</para>
    /// <para>Expected outcome: One message for each such seat that a client holds. Nothing when the beat was not refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="claims">The seat claims.</param>
    /// <param name="battles">The battle runner.</param>
    /// <param name="humansWithPlan">The human seats that had a plan before the beat resolved.</param>
    /// <param name="step">What resolving the beat gave.</param>
    public static void Send(SeatClaims claims, BattleRunner battles, IEnumerable<SeatId> humansWithPlan, BeatStep step)
    {
        ArgumentNullException.ThrowIfNull(claims);
        ArgumentNullException.ThrowIfNull(battles);
        ArgumentNullException.ThrowIfNull(humansWithPlan);
        ArgumentNullException.ThrowIfNull(step);
        if (step.Refusal is not { } text)
        {
            return;
        }

        foreach (SeatId seat in humansWithPlan.Where(seat => !battles.HasPlan(seat)))
        {
            claims.Holders.FirstOrDefault(pair => pair.Key == seat).Value?.Send(new RequestRejected(RejectionReason.InvalidOrders, text));
        }
    }
}
