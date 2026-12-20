namespace AgentWars.Presentation.Players;

/// <summary>The words of a confirmation question.</summary>
/// <remarks>
/// <para>Purpose: A heading, a sentence and the confirming button.</para>
/// <para>When to use: Built by <see cref="RemovePlayerText"/> and <see cref="LeaveMatchText"/>.</para>
/// <para>Expected outcome: An immutable record. Cancel is always the other button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The question.</param>
/// <param name="Body">The sentence under it.</param>
/// <param name="ConfirmLabel">The label of the button that confirms.</param>
public sealed record ConfirmText(string Heading, string Body, string ConfirmLabel);
