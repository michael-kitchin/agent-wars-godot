namespace AgentWars.Core.Losses;

/// <summary>How a loss counts in a side's combat record.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's CombatRecordCategory: whether the side that is to blame attacked, the victim attacked first, the fight was close, or the loss is none of these.</para>
/// <para>When to use: In the combat records of the sides.</para>
/// <para>Expected outcome: A member for each category.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CombatRecordCategory
{
    /// <summary>The side that is to blame attacked at range, from the air or with a missile.</summary>
    /// <remarks>
    /// <para>Purpose: The side that is to blame attacked at range, from the air or with a missile.</para>
    /// <para>When to use: By the combat records.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ResponsibleAttacked,

    /// <summary>The victim attacked first, and was lost to return fire.</summary>
    /// <remarks>
    /// <para>Purpose: The victim attacked first, and was lost to return fire.</para>
    /// <para>When to use: By the combat records.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    VictimAttacked,

    /// <summary>The loss was in a melee.</summary>
    /// <remarks>
    /// <para>Purpose: The loss was in a melee.</para>
    /// <para>When to use: By the combat records.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CloseCombat,

    /// <summary>Any other loss.</summary>
    /// <remarks>
    /// <para>Purpose: Any other loss.</para>
    /// <para>When to use: By the combat records.</para>
    /// <para>Expected outcome: The member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Other,
}
