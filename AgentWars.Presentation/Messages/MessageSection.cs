using System.Collections.Immutable;

namespace AgentWars.Presentation.Messages;

/// <summary>One section of a tab's body.</summary>
/// <remarks>
/// <para>Purpose: Electron's `AiStrategyToastSection`: the Messages section with its broadcast and lines, or the Strategy section with its text.</para>
/// <para>When to use: By <see cref="MessageSections"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">`Messages` or `Strategy`.</param>
/// <param name="Body">The strategy text, or empty.</param>
/// <param name="Broadcast">The broadcast, or null.</param>
/// <param name="Lines">The lines to other sides, in side order.</param>
public sealed record MessageSection(string Title, string Body, string? Broadcast, ImmutableArray<SpokenLine> Lines);
