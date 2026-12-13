namespace AgentWars.Core.Operations;

/// <summary>Where an operation is in its sequence.</summary>
/// <remarks>
/// <para>Purpose: The advance and the briefing name the same four stages.</para>
/// <para>When to use: When an operation is stored or advanced.</para>
/// <para>Expected outcome: <c>Muster</c>, then <c>Transit</c>, then <c>Assault</c>, or <c>Return</c> when the ships turn back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OperationPhase
{
    /// <summary>The force gathers at its port.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the force gathers at its port</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Muster,

    /// <summary>The force is on its way to the landing hex.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the force is on its way to the landing hex</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Transit,

    /// <summary>The force has landed and attacks.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the force has landed and attacks</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Assault,

    /// <summary>The ships turn back.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the case where the ships turn back</para>
    /// <para>When to use: When code, a prompt or the match file branches on this case.</para>
    /// <para>Expected outcome: A member that stores under its lower case name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Return,
}
