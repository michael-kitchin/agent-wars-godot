namespace AgentWars.Core.Operations;

/// <summary>The rules of lifts by sea.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class LiftRules
{
    /// <summary>The hexes round a lift target within which enemy units count against the lift</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int ObjectiveClearRadius = 2;
}
