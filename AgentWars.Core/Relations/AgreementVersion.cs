using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Relations;

/// <summary>The state of one agreement at the end of a turn in which it changed.</summary>
/// <remarks>
/// <para>Purpose: Lets a chart draw how an agreement went from proposed to active to ended, turn by turn.</para>
/// <para>When to use: Recorded by <see cref="RelationsRecorder"/> when any part of an agreement's row changes. A later change in the same turn replaces the version of that turn.</para>
/// <para>Expected outcome: An immutable value. A lapsed or expired agreement has no version of its own, because those are worked out on read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The agreement's number.</param>
/// <param name="TurnNumber">The turn in which the change was made.</param>
/// <param name="Status">The stored status.</param>
/// <param name="EndTurn">The last turn of the agreement.</param>
/// <param name="Intention">The intent and reason.</param>
public sealed record AgreementVersion(int Id, int TurnNumber, AgreementStatus Status, int EndTurn, AgreementIntention Intention)
{
    /// <summary>The terms as the commander wrote them.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the words of the agreement.</para>
    /// <para>When to use: Read by a chart.</para>
    /// <para>Expected outcome: A text, empty when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Terms { get; init; } = string.Empty;

    /// <summary>The hexes of a no-entry zone.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the zone as it stood.</para>
    /// <para>When to use: Read by a chart.</para>
    /// <para>Expected outcome: The cells, empty for a kind with no zone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Zone { get; init; } = [];

    /// <summary>Tells whether another version holds the same state.</summary>
    /// <remarks>
    /// <para>Purpose: A record compares an array by reference, so a change is found by comparing the cells one by one.</para>
    /// <para>When to use: By the recorder, to find the rows that changed.</para>
    /// <para>Expected outcome: True when status, end turn, intent, reason, terms and zone are the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other version.</param>
    /// <returns>Whether the state is the same.</returns>
    public bool HasSameState(AgreementVersion other) =>
        other is not null && Status == other.Status && EndTurn == other.EndTurn && Intention == other.Intention && string.Equals(Terms, other.Terms, StringComparison.Ordinal) && Zone.AsSpan().SequenceEqual(other.Zone.AsSpan());
}
