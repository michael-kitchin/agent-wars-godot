using System.Collections.Immutable;

namespace AgentWars.Core.Replies;

/// <summary>What applying the rows of a reply changed, and what it left for the rest of the consultation.</summary>
/// <remarks>
/// <para>Purpose: The reference changes the match while it reads a reply: standing orders, cargo, queues, hires and dismissals. This holds those facts, and the moves, ranged attacks and embark orders the rows asked for, in the order written.</para>
/// <para>When to use: Returned by <see cref="ReplyApplication.ApplyRows"/>, once for each reply that is read.</para>
/// <para>Expected outcome: A value that never changes. The repair of a reply and the orders of the final reply read it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ReplyRowEffects
{
    /// <summary>Gets the moves the rows asked for, in order, with the unit as written.</summary>
    public ImmutableArray<UnitCellRow> Moves { get; init; } = [];

    /// <summary>Gets the ranged attacks the rows asked for, in order.</summary>
    public ImmutableArray<UnitCellRow> RangedAttacks { get; init; } = [];

    /// <summary>Gets the embark orders the rows asked for, in order.</summary>
    public ImmutableArray<OrderEntry.Embark> Embarks { get; init; } = [];

    /// <summary>Gets every reason a row was refused, in the order the reference lists them: order rows, production, then the other fields.</summary>
    public ImmutableArray<string> DropReasons { get; init; } = [];

    /// <summary>Gets the units that the rows of a strategic reply took off their carriers, with the carrier each one left, in order.</summary>
    public ImmutableArray<UnitLanding> Landings { get; init; } = [];

    /// <summary>Gets the number of standing orders the rows gave or cancelled.</summary>
    public int AppliedStandingOrderCount { get; init; }

    /// <summary>Gets the units, as written, whose standing order a row gave or cancelled.</summary>
    public ImmutableArray<string> StandingOrderUnits { get; init; } = [];

    /// <summary>Gets the number of production rows that were applied.</summary>
    public int ProductionAppliedCount { get; init; }

    /// <summary>Gets a value that says the reply had actor rows and none of them did anything.</summary>
    /// <remarks>The repair of a reply asks for this together with <see cref="ProductionAppliedCount"/>.</remarks>
    public bool EveryActorRowDropped { get; init; }
}
