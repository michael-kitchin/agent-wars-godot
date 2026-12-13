using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Commanders;

/// <summary>What a commander wants its seat to do this turn: edits to apply first, then explicit orders.</summary>
/// <remarks>
/// <para>Purpose: Carries an AI seat's whole plan in the same two parts a human sends, so the host checks both kinds the same way.</para>
/// <para>When to use: Returned by <see cref="ICommander.PlanAsync"/> and by <see cref="ScriptedPlay.Plan"/>.</para>
/// <para>Expected outcome: An immutable value. It may hold illegal rows, which the host drops one by one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Edits">The edits to apply in order.</param>
/// <param name="Orders">The explicit orders: moves, ranged attacks, air strikes, ferries, air drops and missile launches, at most one of a kind for each unit.</param>
public sealed record CommanderPlan(ImmutableArray<SeatEdit> Edits, OrderSet Orders)
{
    /// <summary>The plan that does nothing.</summary>
    /// <remarks>
    /// <para>Purpose: What a seat gets when its commander is late, fails or has nothing to do.</para>
    /// <para>When to use: Wherever an empty plan is needed.</para>
    /// <para>Expected outcome: No edits and no orders.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static CommanderPlan Empty { get; } = new([], OrderSet.Empty);
}
