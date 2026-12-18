using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>What a gesture in a battle came to.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen whether to ignore the gesture, deselect, show a refusal or take the new drafts.</para>
/// <para>When to use: Returned by <see cref="BattleOrderPlanner.Plan"/>.</para>
/// <para>Expected outcome: A refusal has its text. A march or an aimed order has the new drafts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What the gesture came to.</param>
public sealed record BattlePlanResult(PlanKind Kind)
{
    /// <summary>The text of a refusal, shown as a toast.</summary>
    public string? Refusal { get; init; }

    /// <summary>The drafts after the gesture, for a march, a ferry or an aimed order.</summary>
    public BattleDrafts? Drafts { get; init; }

    /// <summary>Tells whether the selection ends with the gesture.</summary>
    public bool ClearsSelection => Kind is PlanKind.Deselect or PlanKind.March or PlanKind.Drafts;

    /// <summary>Tells whether the aim ends with the gesture.</summary>
    public bool EndsAim => Kind == PlanKind.Drafts;
}
