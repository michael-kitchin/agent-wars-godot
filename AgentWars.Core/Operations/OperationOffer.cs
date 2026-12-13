namespace AgentWars.Core.Operations;

/// <summary>The two turns that time the offer of an operation to a commander.</summary>
/// <remarks>
/// <para>Purpose: The engine waits a fixed number of turns after it announces an operation, and after a clear one is offered, before it launches.</para>
/// <para>When to use: By the offer rules and the match file.</para>
/// <para>Expected outcome: A record with the turns, or nulls when nothing is on offer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="AnnouncedTurn">The turn on which an operation was announced, or null.</param>
/// <param name="ClearOfferTurn">The turn on which a clear operation was offered, or null.</param>
public sealed record OperationOffer(int? AnnouncedTurn, int? ClearOfferTurn)
{
    /// <summary>The offer of a seat that has been offered nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A missing row and a cleared row both mean this offer.</para>
    /// <para>When to use: When a seat has no stored offer.</para>
    /// <para>Expected outcome: An offer with two nulls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OperationOffer Empty { get; } = new(null, null);
}
