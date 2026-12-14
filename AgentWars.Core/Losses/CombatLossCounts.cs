namespace AgentWars.Core.Losses;

/// <summary>The losses counted for one side, by category.</summary>
/// <remarks>
/// <para>Purpose: The reference's CombatLossCounts.</para>
/// <para>When to use: In the combat records of the sides.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Total">All the losses.</param>
/// <param name="ResponsibleAttacked">Losses to attacks by the side to blame.</param>
/// <param name="VictimAttacked">Losses to return fire.</param>
/// <param name="CloseCombat">Losses in melee.</param>
/// <param name="Other">Other losses.</param>
public sealed record CombatLossCounts(int Total, int ResponsibleAttacked, int VictimAttacked, int CloseCombat, int Other)
{
    /// <summary>Counts that are all zero.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's zeroCounts.</para>
    /// <para>When to use: At the start of a count.</para>
    /// <para>Expected outcome: Zero in every category.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CombatLossCounts Zero { get; } = new(0, 0, 0, 0, 0);

    /// <summary>Adds one loss.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the loss in its category and in the total.</para>
    /// <para>When to use: While a record is built.</para>
    /// <para>Expected outcome: The new counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="category">The loss's category.</param>
    public CombatLossCounts With(CombatRecordCategory category) => category switch
    {
        CombatRecordCategory.ResponsibleAttacked => this with { Total = Total + 1, ResponsibleAttacked = ResponsibleAttacked + 1 },
        CombatRecordCategory.VictimAttacked => this with { Total = Total + 1, VictimAttacked = VictimAttacked + 1 },
        CombatRecordCategory.CloseCombat => this with { Total = Total + 1, CloseCombat = CloseCombat + 1 },
        _ => this with { Total = Total + 1, Other = Other + 1 },
    };
}
