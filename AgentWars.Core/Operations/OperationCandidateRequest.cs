using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>What a search for operation candidates needs.</summary>
/// <remarks>
/// <para>Purpose: Ports the argument object of <c>operationCandidatesForSeat</c>.</para>
/// <para>When to use: Built for the Operation Options table, a reply that names a city and the engine's own launch.</para>
/// <para>Expected outcome: A value that is never changed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record OperationCandidateRequest
{
    /// <summary>The commander's view</summary>
    /// <remarks>
    /// <para>Purpose: Holds the map, the match and the seat.</para>
    /// <para>When to use: Read for every search.</para>
    /// <para>Expected outcome: The view of the consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required CommanderView View { get; init; }

    /// <summary>The operations that run now</summary>
    /// <remarks>
    /// <para>Purpose: Their units and ships are not free, and their count limits the slots.</para>
    /// <para>When to use: Read for every search.</para>
    /// <para>Expected outcome: The seat's stored operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<Operation> Active { get; init; }

    /// <summary>The units that other rules hold back</summary>
    /// <remarks>
    /// <para>Purpose: A held unit is never picked for an operation.</para>
    /// <para>When to use: Read when the protected units are listed.</para>
    /// <para>Expected outcome: Empty when nothing is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<UnitId> WithheldIds { get; init; } = ImmutableHashSet<UnitId>.Empty;

    /// <summary>Whether land rows are listed</summary>
    /// <remarks>
    /// <para>Purpose: Only the briefing table lists land rows.</para>
    /// <para>When to use: Read when the search starts.</para>
    /// <para>Expected outcome: False for the engine's own launch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeLand { get; init; }

    /// <summary>The one row to find, if the search is limited to a city and a method</summary>
    /// <remarks>
    /// <para>Purpose: A reply that names a row asks for that row alone.</para>
    /// <para>When to use: Read when the search starts.</para>
    /// <para>Expected outcome: Null for the whole table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OperationFocus? Only { get; init; }
}
