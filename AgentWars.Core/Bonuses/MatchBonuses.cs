namespace AgentWars.Core.Bonuses;

/// <summary>The four optional bonuses of a match and the month it starts in.</summary>
/// <remarks>
/// <para>Purpose: Holds the levels the host chose, so every rule reads the same bonuses.</para>
/// <para>When to use: In <c>MatchSettings.Bonuses</c>.</para>
/// <para>Expected outcome: An immutable value. <see cref="Off"/> is what a match without the setting gets.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Origin">The bonus for fighting near the unit's birth area.</param>
/// <param name="Terrain">The terrain bonus. It changes only tactical battles, so no rule reads it yet.</param>
/// <param name="Weather">The weather bonus, which slows and weakens units.</param>
/// <param name="Tech">The tech bonus for units born in highly urban hexes.</param>
/// <param name="StartMonth">The month of the first turn, 1 for January to 12 for December.</param>
public sealed record MatchBonuses(BonusLevel Origin, BonusLevel Terrain, BonusLevel Weather, BonusLevel Tech, int StartMonth)
{
    /// <summary>Every bonus off, starting in January.</summary>
    /// <remarks>
    /// <para>Purpose: The value of a match that names no bonuses, which keeps older results unchanged.</para>
    /// <para>When to use: As the default of the settings.</para>
    /// <para>Expected outcome: Four <see cref="BonusLevel.Off"/> levels and month 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchBonuses Off { get; } = new(BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1);

    /// <summary>Every bonus low, starting in January, as the reference's new game screen does before a player changes it.</summary>
    /// <remarks>
    /// <para>Purpose: The bonuses of a hosted match until the host can choose them.</para>
    /// <para>When to use: When a match is made without a choice.</para>
    /// <para>Expected outcome: Four <see cref="BonusLevel.Low"/> levels and month 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchBonuses Default { get; } = new(BonusLevel.Low, BonusLevel.Low, BonusLevel.Low, BonusLevel.Low, 1);
}
