namespace AgentWars.Core.Operations;

/// <summary>How the ground units of an operation reach the objective.</summary>
/// <remarks>
/// <para>Purpose: Lets the advance of an operation branch on the method without text checks.</para>
/// <para>When to use: When an operation is stored or advanced.</para>
/// <para>Expected outcome: <c>Sea</c> for a landing by ship or <c>Air</c> for infantry dropped from one air unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationMethod
{
    /// <summary>A landing by ship.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where a landing by ship</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Sea,

    /// <summary>Infantry dropped from one air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where infantry dropped from one air unit</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Air,
}
