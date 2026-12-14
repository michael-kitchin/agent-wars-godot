using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Diplomacy;

/// <summary>The fields a commander may change on an agreement it recorded.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementUpdate</c>.</para>
/// <para>When to use: When a reply keeps, changes or closes an agreement.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record AgreementUpdate
{
    /// <summary>The number of the agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the agreement to change.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: An unknown number changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Id { get; init; }

    /// <summary>The terms.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the terms.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: The text as it will be stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Terms { get; init; }

    /// <summary>The zone.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the zone.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: Empty for a kind without a zone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell> Zone { get; init; }

    /// <summary>The last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the last turn.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: Already limited to the span of the kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EndTurn { get; init; }

    /// <summary>The status.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps, accepts or closes the agreement.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: The new status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementStatus Status { get; init; }

    /// <summary>The intent.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the private intent.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: The new intent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required AgreementIntent Intent { get; init; }

    /// <summary>The reason.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the private reason.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: The text as it will be stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Reason { get; init; }

    /// <summary>The turn of the change.</summary>
    /// <remarks>
    /// <para>Purpose: Dates the change.</para>
    /// <para>When to use: By <see cref="AgreementRecords.Update"/>.</para>
    /// <para>Expected outcome: Stored only when a field changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }
}
