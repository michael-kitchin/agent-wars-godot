namespace AgentWars.Presentation.Players;

/// <summary>One choice of the drop dialog.</summary>
/// <remarks>
/// <para>Purpose: Title, explanation and state of a choice.</para>
/// <para>When to use: In a <see cref="DropDialogView"/>.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">What it answers.</param>
/// <param name="Title">The bold line.</param>
/// <param name="Description">The line under it.</param>
/// <param name="Enabled">Whether it can be chosen.</param>
/// <param name="DisabledTip">Why it cannot, or null.</param>
public sealed record DropOption(DropAnswerKind Kind, string Title, string Description, bool Enabled, string? DisabledTip);
