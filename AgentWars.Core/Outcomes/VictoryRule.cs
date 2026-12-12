namespace AgentWars.Core.Outcomes;

/// <summary>How a match is won.</summary>
/// <remarks>
/// <para>Purpose: Holds the two rules of the reference.</para>
/// <para>When to use: In the match settings.</para>
/// <para>Expected outcome: One rule for each match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum VictoryRule
{
    /// <summary>Play until one side is left.</summary>
    /// <remarks>
    /// <para>Purpose: The deathmatch rule, with no turn limit.</para>
    /// <para>When to use: When no limit is wanted.</para>
    /// <para>Expected outcome: Ends when one side stands.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    LastSideStanding,

    /// <summary>The side with the most city hexes wins at the turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: The rule with a limit.</para>
    /// <para>When to use: When a limit is wanted.</para>
    /// <para>Expected outcome: Ends at the limit or sooner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MostCityHexesAtTurnLimit,
}
