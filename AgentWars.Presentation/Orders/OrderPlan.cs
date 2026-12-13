using System.Collections.Immutable;
using AgentWars.Core.Orders;

namespace AgentWars.Presentation.Orders;

/// <summary>The answer of the planner to a double-click.</summary>
/// <remarks>
/// <para>Purpose: Carries what to do, and the data for it, so the Godot input only copies values.</para>
/// <para>When to use: Built by <see cref="OrderPlanner.Plan"/>.</para>
/// <para>Expected outcome: An immutable plan. Only the member that goes with <see cref="Kind"/> is filled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What to do.</param>
public sealed record OrderPlan(PlanKind Kind)
{
    /// <summary>The reason for a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: The toast shows it as an error.</para>
    /// <para>When to use: When <see cref="Kind"/> is <see cref="PlanKind.Refused"/>.</para>
    /// <para>Expected outcome: The core's own text, or one of the refusals in the order lifecycle document, with the unit's name in front for a group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; init; }

    /// <summary>The marches to send as edits.</summary>
    /// <remarks>
    /// <para>Purpose: One request for each selected unit.</para>
    /// <para>When to use: When <see cref="Kind"/> is <see cref="PlanKind.March"/>.</para>
    /// <para>Expected outcome: Requests that the core's checks accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<StandingOrderRequest> Marches { get; init; } = [];

    /// <summary>The drafts after the change.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the client's drafts.</para>
    /// <para>When to use: When <see cref="Kind"/> is <see cref="PlanKind.Drafts"/>.</para>
    /// <para>Expected outcome: The old drafts with the new orders in place of those of the same units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OrderDrafts? Drafts { get; init; }

    /// <summary>Whether the selection should clear.</summary>
    /// <remarks>
    /// <para>Purpose: A queued targeted order, a march and a deselect all clear it. A refusal keeps it.</para>
    /// <para>When to use: After acting on the plan.</para>
    /// <para>Expected outcome: True for deselect, march and drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ClearsSelection => Kind is PlanKind.Deselect or PlanKind.March or PlanKind.Drafts;

    /// <summary>Whether the aim should turn off.</summary>
    /// <remarks>
    /// <para>Purpose: A successful aimed double-click ends the aim. A refused one never does.</para>
    /// <para>When to use: After acting on the plan.</para>
    /// <para>Expected outcome: True only for drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool EndsAim => Kind == PlanKind.Drafts;
}
