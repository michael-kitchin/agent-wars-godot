namespace AgentWars.Core.Operations;

/// <summary>How a menu row or a launch command reaches the objective.</summary>
/// <remarks>
/// <para>Purpose: A land row only sets the campaign target and is never a stored operation.</para>
/// <para>When to use: When an operation menu is built or a launch is read, and by posture settings.</para>
/// <para>Expected outcome: <c>Land</c>, <c>Sea</c> or <c>Air</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationChoiceMethod
{
    /// <summary>A campaign target that the ground units walk to.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where a campaign target that the ground units walk to</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Land,

    /// <summary>A landing by ship.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where a landing by ship</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Sea,

    /// <summary>An air drop.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where an air drop</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Air,
}
