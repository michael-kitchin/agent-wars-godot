using System.Collections.Immutable;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Consultations;

/// <summary>What a consultation gave back.</summary>
/// <remarks>
/// <para>Purpose: Carries the orders, or the reason there are none, with the counts the host logs. It holds no prompt and no reply text.</para>
/// <para>When to use: Returned by <see cref="Consultation.RunAsync"/>.</para>
/// <para>Expected outcome: An immutable record. A finished consultation has an outcome. A budget that ran out is a success with no orders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ConsultResult
{
    /// <summary>How the consultation ended.</summary>
    /// <remarks>
    /// <para>Purpose: The one fact the host reads first.</para>
    /// <para>When to use: Read it before the other members.</para>
    /// <para>Expected outcome: One value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultOutcomeKind Kind { get; init; }

    /// <summary>The reason of a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host say why no orders came.</para>
    /// <para>When to use: Read it when the consultation failed or was canceled.</para>
    /// <para>Expected outcome: Null on a success.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Error { get; init; }

    /// <summary>The orders of the final reply and what came with them.</summary>
    /// <remarks>
    /// <para>Purpose: What the host applies to the match.</para>
    /// <para>When to use: Read it when the consultation finished.</para>
    /// <para>Expected outcome: Null when no orders came, including when the budget ran out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplyOutcome? Outcome { get; init; }

    /// <summary>How often each tool group was used.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the commander looked at.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: One entry for each group of the registry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableDictionary<string, int> ToolCounts { get; init; }

    /// <summary>What the calls cost and used.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the price of the consultation.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: The totals.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultUsage Usage { get; init; }

    /// <summary>What happened during the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each attempt and fallback.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: The counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ConsultTelemetry Telemetry { get; init; }

    /// <summary>Whether the consultation gave a result that the host may apply.</summary>
    /// <remarks>
    /// <para>Purpose: A short test for the host.</para>
    /// <para>When to use: Read it before <see cref="Outcome"/>.</para>
    /// <para>Expected outcome: True for a finished consultation and for a budget that ran out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Success => Kind is ConsultOutcomeKind.Finished or ConsultOutcomeKind.BudgetExceeded;
}
