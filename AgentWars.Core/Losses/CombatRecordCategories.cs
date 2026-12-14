namespace AgentWars.Core.Losses;

/// <summary>Maps loss groups to record categories.</summary>
/// <remarks>
/// <para>Purpose: The reference's COMBAT_RECORD_CATEGORY_BY_CAUSE.</para>
/// <para>When to use: When a loss is counted in a combat record.</para>
/// <para>Expected outcome: The category of each loss group.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CombatRecordCategories
{
    /// <summary>Gives the category of a loss group.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: When a loss is counted.</para>
    /// <para>Expected outcome: Ranged, air strike and missile strike losses are responsible-attacked, return fire is victim-attacked, melee is close combat and the rest is other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bucket">The loss group.</param>
    public static CombatRecordCategory Of(LossBucket bucket) => bucket switch
    {
        LossBucket.Ranged or LossBucket.AirStrike or LossBucket.MissileStrike => CombatRecordCategory.ResponsibleAttacked,
        LossBucket.Melee => CombatRecordCategory.CloseCombat,
        LossBucket.ReturnFire => CombatRecordCategory.VictimAttacked,
        _ => CombatRecordCategory.Other,
    };
}
