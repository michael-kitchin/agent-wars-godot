namespace AgentWars.Core.Operations;

/// <summary>Who started an operation.</summary>
/// <remarks>
/// <para>Purpose: A later choice can tell an engine launch from a commander launch.</para>
/// <para>When to use: When an operation is stored.</para>
/// <para>Expected outcome: <c>Engine</c> when the turn advance started it, <c>Commander</c> when a later command did.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationSource
{
    /// <summary>The turn advance started it.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the turn advance started it</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Engine,

    /// <summary>The commander started it with a command.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the commander started it with a command</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Commander,
}
