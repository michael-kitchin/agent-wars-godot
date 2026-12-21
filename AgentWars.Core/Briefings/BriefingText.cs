namespace AgentWars.Core.Briefings;

/// <summary>The briefing text and the facts the opening message reads from it.</summary>
/// <remarks>
/// <para>Purpose: The opening message asks for a Best Options row, production, campaign orders or an operation only when the briefing has one.</para>
/// <para>When to use: Returned by <see cref="BriefingFormatter"/>.</para>
/// <para>Expected outcome: The text and four flags.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The briefing.</param>
/// <param name="HasBestOptionsTable">Whether the Best Options table is in it.</param>
/// <param name="HasProductionAttention">Whether the production attention bullet is in it.</param>
/// <param name="HasCampaignOrders">Whether the campaign attention bullet is in it.</param>
/// <param name="HasOperationOptions">Whether any operation is offered.</param>
public sealed record BriefingText(string Text, bool HasBestOptionsTable, bool HasProductionAttention, bool HasCampaignOrders, bool HasOperationOptions)
{
    /// <summary>How many assessments the briefing was built from.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts the precomputed assessments (the seat's units and the hexes that hold another side's units) as uses of the precomputation group, and shows that count on its Commanders tab.</para>
    /// <para>When to use: Read by the consultation after the prompt is built, when precomputation is on.</para>
    /// <para>Expected outcome: The number of unit assessments plus the number of distinct hexes that hold units of other owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Assessed { get; init; }
}
