namespace AgentWars.Presentation.Commanders;

/// <summary>One item of the model list.</summary>
/// <remarks>
/// <para>Purpose: The ID that is chosen and the label that is shown.</para>
/// <para>When to use: In <see cref="ModelChoices.List"/>.</para>
/// <para>Expected outcome: An immutable value. The first item has an empty ID.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The model's ID, or an empty text for "— Select model —".</param>
/// <param name="Label">The text shown.</param>
public sealed record ModelChoice(string Id, string Label);
