namespace AgentWars.Core.Units;

/// <summary>How large a match is, which sets the unit caps.</summary>
/// <remarks>
/// <para>Purpose: Scales the number of units that a side may field.</para>
/// <para>When to use: Chosen when a match is created.</para>
/// <para>Expected outcome: Small caps are the baseline, medium doubles them and large triples them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum GameSize
{
    /// <summary>The baseline caps.</summary>
    /// <remarks>
    /// <para>Purpose: The default match size.</para>
    /// <para>When to use: When nothing else is chosen.</para>
    /// <para>Expected outcome: Multiplier 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Small,

    /// <summary>Twice the baseline caps.</summary>
    /// <remarks>
    /// <para>Purpose: A longer match.</para>
    /// <para>When to use: When chosen at creation.</para>
    /// <para>Expected outcome: Multiplier 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Medium,

    /// <summary>Three times the baseline caps.</summary>
    /// <remarks>
    /// <para>Purpose: The largest match.</para>
    /// <para>When to use: When chosen at creation.</para>
    /// <para>Expected outcome: Multiplier 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Large,
}
