namespace AgentWars.Presentation.Orders;

/// <summary>Which targeted order the next double-click gives.</summary>
/// <remarks>
/// <para>Purpose: The aim buttons of the selection panel turn one of these on. With none, a double-click plans a march or a ferry.</para>
/// <para>When to use: Held by the order input and passed to <see cref="OrderPlanner"/>.</para>
/// <para>Expected outcome: One mode at a time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AimMode
{
    /// <summary>No aim: a double-click plans a march, or a ferry for air units.</summary>
    /// <remarks>
    /// <para>Purpose: The default state.</para>
    /// <para>When to use: When no aim button is on.</para>
    /// <para>Expected outcome: Marches and ferries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    None,

    /// <summary>Ranged attack by armor and fleets.</summary>
    /// <remarks>
    /// <para>Purpose: The Ranged button.</para>
    /// <para>When to use: When the ranged aim is on.</para>
    /// <para>Expected outcome: Ranged attack drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ranged,

    /// <summary>Air strike by air units.</summary>
    /// <remarks>
    /// <para>Purpose: The Strike button, with a target type.</para>
    /// <para>When to use: When the strike aim is on.</para>
    /// <para>Expected outcome: Air strike drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Strike,

    /// <summary>Air drop of the infantry aboard an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: The Drop button.</para>
    /// <para>When to use: When the drop aim is on.</para>
    /// <para>Expected outcome: Air drop drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Drop,

    /// <summary>Launch of missiles.</summary>
    /// <remarks>
    /// <para>Purpose: The Launch button.</para>
    /// <para>When to use: When the launch aim is on.</para>
    /// <para>Expected outcome: Missile launch drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Launch,
}
