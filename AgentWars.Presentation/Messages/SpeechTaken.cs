using System.Collections.Immutable;

namespace AgentWars.Presentation.Messages;

/// <summary>The result of taking words or lines into the store.</summary>
/// <remarks>
/// <para>Purpose: The store is immutable, so it hands back the new store and the dispatches that changed.</para>
/// <para>When to use: Returned by <see cref="CommanderSpeech"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Speech">The new store.</param>
/// <param name="Changed">The dispatches that are new or changed, oldest turn first and then in side order. Empty after a restart, because history is not news.</param>
public sealed record SpeechTaken(CommanderSpeech Speech, ImmutableArray<CommanderDispatch> Changed);
