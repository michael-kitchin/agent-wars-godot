namespace AgentWars.Presentation.Commanders;

/// <summary>One item of the reasoning list.</summary>
/// <remarks>
/// <para>Purpose: The value that is chosen and the label that is shown.</para>
/// <para>When to use: In <see cref="EffortChoices"/>.</para>
/// <para>Expected outcome: An immutable value. An empty value means the model's default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Value">The effort, or an empty text for "Model default".</param>
/// <param name="Label">The text shown, such as "High (default)".</param>
public sealed record EffortChoice(string Value, string Label);
