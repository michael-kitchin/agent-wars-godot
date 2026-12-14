using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>One agreement as its commander reads it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementView</c>. The number is for the commander only.</para>
/// <para>When to use: From <see cref="AgreementLedger.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The number the commander names in a reply.</param>
/// <param name="Counterpart">The partner.</param>
/// <param name="CounterpartCode">The partner's side code.</param>
/// <param name="CounterpartLabel">The partner's home region name.</param>
/// <param name="Kind">The kind.</param>
/// <param name="Terms">The terms.</param>
public sealed record AgreementView(int Id, SeatId Counterpart, string CounterpartCode, string CounterpartLabel, AgreementKind Kind, string Terms)
{
    /// <summary>The codes of the zone hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> ZoneCodes { get; init; } = [];

    /// <summary>The side code of the third side, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AgainstCode { get; init; }

    /// <summary>The home region name of the third side, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? AgainstLabel { get; init; }

    /// <summary>The first turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StartTurn { get; init; }

    /// <summary>The last turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int EndTurn { get; init; }

    /// <summary>How the agreement stands.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementStanding Standing { get; init; }

    /// <summary>The turn it closed, or null for an open or expired one.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ClosedTurn { get; init; }

    /// <summary>Why the game ended it, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementCloseCause? GameCloseCause { get; init; }

    /// <summary>The commander's intent.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementIntent Intent { get; init; }

    /// <summary>The commander's last decision, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementDecision? Decision { get; init; }

    /// <summary>The reason of the decision.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? DecisionReason { get; init; }

    /// <summary>The turn of the decision.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? DecisionTurn { get; init; }

    /// <summary>The evidence line of an open agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Holds one field of the view.</para>
    /// <para>When to use: Read by the prompt lines.</para>
    /// <para>Expected outcome: The line, or null for a closed agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Evidence { get; init; }
}
