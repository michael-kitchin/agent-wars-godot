namespace AgentWars.Core.Operations;

/// <summary>The note that tells a commander why its operation order was refused.</summary>
/// <remarks>
/// <para>Purpose: The refusal is shown on the next turn, and only on that turn.</para>
/// <para>When to use: By the operation commands and the briefing.</para>
/// <para>Expected outcome: A note with the turn it was written and its text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The turn on which the note was written.</param>
/// <param name="Text">The refusal text, never empty.</param>
public sealed record OperationNote(int Turn, string Text);
