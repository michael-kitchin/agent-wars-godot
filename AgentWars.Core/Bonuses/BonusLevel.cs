namespace AgentWars.Core.Bonuses;

/// <summary>How strong one optional bonus is in a match.</summary>
/// <remarks>
/// <para>Purpose: Names the three levels that the reference's new game screen offers for each bonus.</para>
/// <para>When to use: In <see cref="MatchBonuses"/> and the rules that read a bonus.</para>
/// <para>Expected outcome: <see cref="Off"/> is the zero value, so a bonus that is left out is off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BonusLevel
{
    /// <summary>The bonus does nothing.</summary>
    Off = 0,

    /// <summary>The bonus has its smaller effect.</summary>
    Low = 1,

    /// <summary>The bonus has its larger effect.</summary>
    High = 2,
}
