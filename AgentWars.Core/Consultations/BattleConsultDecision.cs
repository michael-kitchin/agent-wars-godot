using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>What the events of a beat say about consulting one seat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Carries the seat that is asked, the reasons that fired and the answer of the policy. The talk round and the unread-message override come after it, because they read the messages.</para>
/// <para>When to use: Returned by <see cref="BattleConsults.Evaluate"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Status">The step that decided, or <see cref="BattleConsultStatus.Consult"/>.</param>
/// <param name="Seat">The seat that is asked. It is null while the evaluation stopped before the seat was found.</param>
/// <param name="Overrides">The mandatory reasons that fired: one <c>unit_destroyed</c> for each sub-unit of the seat that was lost.</param>
/// <param name="Subscriptions">The subscriptions that fired, in the order they were made.</param>
/// <param name="PolicyOnly">Whether only the policy asked, with no override and no subscription.</param>
public sealed record BattleConsultDecision(BattleConsultStatus Status, SeatId? Seat, ImmutableArray<ConsultOverride> Overrides, ImmutableArray<FiredSubscription> Subscriptions, bool PolicyOnly)
{
    /// <summary>Gets whether the policy asks for a consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>policyShouldConsult</c>. A message that the seat has not read can still add one.</para>
    /// <para>When to use: By the loop before the talk round.</para>
    /// <para>Expected outcome: True for <see cref="BattleConsultStatus.Consult"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Consult => Status == BattleConsultStatus.Consult;

    /// <summary>Gets why no consultation took place, in the reference's words.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>absenceReason</c> of the result.</para>
    /// <para>When to use: When a seat was not consulted and a commander's card says why.</para>
    /// <para>Expected outcome: <c>consult_failed</c>, <c>no_units_in_battle</c> or <c>no_new_consult</c>, and null for the other steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AbsenceReason => Status switch
    {
        BattleConsultStatus.NoModel => "consult_failed",
        BattleConsultStatus.NoUnits => "no_units_in_battle",
        BattleConsultStatus.NoNewConsult => "no_new_consult",
        _ => null,
    };
}
