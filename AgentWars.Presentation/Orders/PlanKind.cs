namespace AgentWars.Presentation.Orders;

/// <summary>What a double-click turns into.</summary>
/// <remarks>
/// <para>Purpose: The result of <see cref="OrderPlanner.Plan"/> tells the order input what to do next.</para>
/// <para>When to use: Read from <see cref="OrderPlan.Kind"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlanKind
{
    /// <summary>The click means nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click on a coin with nothing to plan leaves the selection alone.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: No change and no toast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ignore,

    /// <summary>The selection clears and nothing is ordered.</summary>
    /// <remarks>
    /// <para>Purpose: A double-click on empty ground where the units already stand, or where a ferry is illegal.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: The selection clears.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Deselect,

    /// <summary>The order was refused, and the text says why.</summary>
    /// <remarks>
    /// <para>Purpose: A refused order shows an error toast and keeps the aim and the selection.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: <see cref="OrderPlan.Refusal"/> holds the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Refused,

    /// <summary>One march for each selected unit, to send as edits at once.</summary>
    /// <remarks>
    /// <para>Purpose: Marches are standing orders on the host.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: <see cref="OrderPlan.Marches"/> holds the requests.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    March,

    /// <summary>New drafts replace the old ones, and the selection and the aim clear.</summary>
    /// <remarks>
    /// <para>Purpose: Ferries and every aimed order stay drafts until Ready.</para>
    /// <para>When to use: Read by the order input.</para>
    /// <para>Expected outcome: <see cref="OrderPlan.Drafts"/> holds the new set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Drafts,
}
