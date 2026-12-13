namespace AgentWars.Core.Operations;

/// <summary>The limits of operations.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class OperationRules
{
    /// <summary>The fewest ground units that an operation needs</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinGroundUnits = 2;

    /// <summary>The most rows that Operation Options lists</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MenuSize = 5;

    /// <summary>The turns a sea operation waits at its port for its force to gather</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MusterTimeoutTurns = 10;

    /// <summary>The share of its ground units that the ships must carry for a sea operation to sail after the timeout</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 0.75.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double SeaRaidTimeoutMinShare = 0.75;
}
