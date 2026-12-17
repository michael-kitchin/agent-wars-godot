using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>A reason that obliges a commander to be consulted.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's mandatory overrides. The type is the reference's own text, because a consultation lists it to the model.</para>
/// <para>When to use: Returned by <see cref="ConsultEvents.Evaluate"/>.</para>
/// <para>Expected outcome: A value that never changes. The fields that do not belong to a type are null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">One of <c>first_consultation</c>, <c>first_combat</c>, <c>new_contact</c>, <c>unit_destroyed</c>, <c>unordered_unit</c>, <c>standing_order_blocked</c>, <c>attack_mix_changed</c>, <c>deadman</c>, <c>campaign_ready</c> and <c>operation_update</c>.</param>
/// <param name="Unit">The unit it is about.</param>
/// <param name="TurnsSince">For <c>deadman</c>, the turns since the last consultation.</param>
public sealed record ConsultOverride(string Type, UnitId? Unit = null, int? TurnsSince = null)
{
    /// <summary>Gets the sub-unit the reason is about, in a battle.</summary>
    /// <remarks>Null outside a battle.</remarks>
    public Battles.SubUnitId? SubUnit { get; init; }

    /// <summary>Gets the sides that could attack before the change, for an attack mix that changed.</summary>
    /// <remarks>The count of the last turn's attackers.</remarks>
    public int? AttackersBefore { get; init; }

    /// <summary>Gets the sides that could attack after the change, for an attack mix that changed.</summary>
    /// <remarks>The count of this turn's attackers.</remarks>
    public int? AttackersAfter { get; init; }

    /// <summary>Gets the targets that could be hit before the change, for an attack mix that changed.</summary>
    /// <remarks>The count of the last turn's targets.</remarks>
    public int? TargetsBefore { get; init; }

    /// <summary>Gets the targets that could be hit after the change, for an attack mix that changed.</summary>
    /// <remarks>The count of this turn's targets.</remarks>
    public int? TargetsAfter { get; init; }
}
