namespace AgentWars.Presentation.Commanders;

/// <summary>What a commander's card shows as words.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>CommanderCardPresentation</c>: the chip, the detail line, whether the card is dimmed, and whether its summary button is off.</para>
/// <para>When to use: By <see cref="CommanderCard.Text"/>, and by the card's row.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Chip">The status chip, such as "Planning 0:07".</param>
/// <param name="Detail">The detail line under the card, or null.</param>
/// <param name="Dimmed">Whether the card is dimmed, which a knocked-out commander's is.</param>
/// <param name="SummaryDisabled">Whether the summary button is off.</param>
public readonly record struct CommanderCardText(string Chip, string? Detail, bool Dimmed, bool SummaryDisabled);
