using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;

namespace AgentWars.Core.Consultations;

/// <summary>The messages of a consultation and the tools it lists.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>buildConsultMessages</c> result, with the tool names and flags that the rest of the consultation reads.</para>
/// <para>When to use: Returned by <see cref="ConsultPrompt"/>.</para>
/// <para>Expected outcome: A system message and one or two user messages.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="System">The system message.</param>
/// <param name="Users">The user messages in order.</param>
/// <param name="Tools">The tool names listed to the commander.</param>
/// <param name="Flags">The tool flags of those tools.</param>
public sealed record ConsultMessages(string System, ImmutableArray<string> Users, ImmutableArray<string> Tools, ToolFlags Flags)
{
    /// <summary>The numbers of the messages that the situation shows as new.</summary>
    /// <remarks>
    /// <para>Purpose: A consultation that succeeds, or ends because its budget ran out, marks exactly these messages as seen.</para>
    /// <para>When to use: Read by the consultation after the prompt is built.</para>
    /// <para>Expected outcome: Empty while the Messages section is not shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> ShownMessageIds { get; init; } = [];

    /// <summary>How many precomputed assessments the briefing holds.</summary>
    /// <remarks>
    /// <para>Purpose: The consultation counts them as uses of the precomputation group, as the reference does.</para>
    /// <para>When to use: Read by the consultation after the prompt is built.</para>
    /// <para>Expected outcome: The seat's unit assessments plus the hexes that hold other owners' units, and 0 for a battle prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Assessed { get; init; }

    /// <summary>Whether the answer may carry decisions about agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the decisions field of the schema and the reader.</para>
    /// <para>When to use: Read by the consultation after the prompt is built.</para>
    /// <para>Expected outcome: True while agreements are in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AgreementDecisions { get; init; }
}
